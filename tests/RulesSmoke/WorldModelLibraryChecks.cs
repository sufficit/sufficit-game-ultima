using System.Security.Cryptography;
using System.Text;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// Model files load, are verified and are replaced with no scene, page or graphics card.
internal static class WorldModelLibraryChecks
{
    internal static void Run(Action<string, bool> check) => RunAsync(check).GetAwaiter().GetResult();

    private static async Task RunAsync(Action<string, bool> check)
    {
        const string pine = "flora.pine", forged = "flora.fern", workshop = "workshop.tree";
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var bytes = File.ReadAllBytes(Path.Combine(root, "assets", "glb", pine + ".glb"));
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var catalog = $$"""
            {"assets":[{"id":"{{pine}}","file":"assets/pine.glb","sha256":"{{hash}}"},
            {"id":"{{forged}}","file":"assets/forged.glb","sha256":"{{new string('0', 64)}}"}]}
            """;
        using var site = new ModelSiteStub(new(StringComparer.Ordinal)
        {
            ["assets/assets.json"] = Encoding.UTF8.GetBytes(catalog),
            ["assets/pine.glb"] = bytes,
            ["assets/forged.glb"] = bytes,
        });
        using var http = new HttpClient(site) { BaseAddress = new Uri("http://site.test/") };
        List<string> dressed = [];
        var library = new WorldModelLibrary
        {
            Http = http,
            Dress = (id, _) => { dressed.Add(id); return Task.CompletedTask; },
        };

        check("A model that was not requested has no reach on the ground", library.Foot(pine) == 0);
        var first = await library.LoadAsync(pine);
        var second = await library.LoadAsync(pine);
        check("A catalog model loads once and is shared", first is not null && ReferenceEquals(first, second) &&
            site.Requests["assets/pine.glb"] == 1 && dressed.SequenceEqual([pine]));
        check("A loaded model has its catalog size and reaches the ground",
            library.Size(pine) == WorldAssetCanon.Size(pine) && library.Foot(pine) > 0);
        check("A solid catalog model is scattered with its collision shape and its reach",
            library.Scattered(pine, "seed") is var (mesh, shape, foot) && mesh.Name == "seed" && shape is not null &&
            foot == library.Foot(pine));
        check("Every placed copy shares the geometry of its model, equal to the scattered one",
            library.Shape(pine) is { } geometry && ReferenceEquals(geometry, library.Shape(pine)) &&
            library.Scattered(pine, pine) is var (_, scattered, _) && scattered is not null &&
            geometry.WorldBounds(System.Numerics.Vector3.Zero, System.Numerics.Quaternion.Identity, System.Numerics.Vector3.One) ==
            scattered.WorldBounds(System.Numerics.Vector3.Zero, System.Numerics.Quaternion.Identity, System.Numerics.Vector3.One));
        check("A file that does not match the signed catalog is refused",
            await library.LoadAsync(forged) is null && site.Requests["assets/forged.glb"] == 1 && library.Loaded(forged) is null);
        check("A refused model is not scattered", library.Scattered(forged, forged) is null && library.Shape(forged) is null);
        check("An unknown model is refused", await library.LoadAsync("flora.unknown") is null);

        check("A model received in the game cannot take a catalog id", !(await library.RegisterAsync(pine, bytes, 2)).Accepted);
        check("A model received in the game needs a model file and a size",
            !(await library.RegisterAsync(workshop, new byte[16], 2)).Accepted &&
            !(await library.RegisterAsync(workshop, bytes, 0)).Accepted && !library.IsRegistered(workshop));
        // Small sizes, so that the 25 cm limit of the reach does not apply.
        var added = await library.RegisterAsync(workshop, bytes, .1);
        var small = library.Foot(workshop);
        var model = library.Loaded(workshop);
        var before = library.Shape(workshop);
        var again = await library.RegisterAsync(workshop, bytes, .2);
        check("Registering a model again replaces it and its size", added is { Accepted: true, Replaced: null } && again.Accepted &&
            model is not null && ReferenceEquals(again.Replaced, model) && !ReferenceEquals(library.Loaded(workshop), model) &&
            library.Size(workshop) == .2 && small > 0 && Math.Abs(library.Foot(workshop) - 2 * small) < 1e-5);
        check("A replaced model has new geometry", before is not null && library.Shape(workshop) is { } after && !ReferenceEquals(before, after));
        check("Copies of a model received in the game block as planted objects do",
            library.Scattered(workshop, workshop) is var (_, planted, _) &&
            planted is not null == WorldObstacleRules.Label(workshop, true) is not null);
        check("Only models that arrived are listed as loaded",
            library.LoadedIds.Order(StringComparer.Ordinal).SequenceEqual([pine, workshop]) && library.Pending == 0);
    }
}
