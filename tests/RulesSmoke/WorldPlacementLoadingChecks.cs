using System.Security.Cryptography;
using System.Text;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// The map's objects load, stand and block with no scene, page or graphics card.
internal static class WorldPlacementLoadingChecks
{
    internal static void Run(Action<string, bool> check) => RunAsync(check).GetAwaiter().GetResult();

    private static async Task RunAsync(Action<string, bool> check)
    {
        const string tree = "workshop.tree", pine = "flora.pine";
        const string first = """
            [{"uid":"lamp","asset":"prop.lantern","x":1,"z":0},{"uid":"far","asset":"workshop.tree","x":9,"z":0},
            {"uid":"near","asset":"workshop.tree","x":2,"z":0},{"uid":"lost","asset":"workshop.unknown","x":3,"z":0}]
            """;
        const string second = """[{"uid":"new","asset":"workshop.tree","x":4,"z":0},{"uid":"lamp2","asset":"prop.lantern","x":5,"z":0}]""";
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var bytes = File.ReadAllBytes(Path.Combine(root, "assets", "glb", pine + ".glb"));
        static double Ground(double x, double z) => 3;

        var library = new WorldModelLibrary();
        await library.RegisterAsync(tree, bytes, 2);
        var garden = new WorldGardenObjects<WorldScatterSet>();
        List<string> events = [];
        List<WorldPlacementModel> shown = [];
        Task<bool> Place(string json) => WorldPlacementLoading.RunAsync(json, library, garden, 0, 0, Ground,
            replaced => events.Add(replaced ? "replace" : "fill"),
            model => { events.Add(model.Request.Uid); shown.Add(model); });

        check("The first map fills the garden nearest first, lanterns last, without unknown models",
            await Place(first) && events.SequenceEqual(["near", "far", "fill", "lamp"]));
        check("Objects of the map stand on the ground as they are shown",
            shown.All(model => Math.Abs(model.Placed.Translation.Y - 2.98f) < .0001f &&
                ReferenceEquals(garden.Placed.All[model.Request.Uid], model.Placed)));
        check("A placed model has its geometry and a lantern the engine's own shape",
            ReferenceEquals(garden.Placed.All["near"].Shape, library.Shape(tree)) && library.Shape(tree) is not null &&
            shown[^1] is { Source: null, Canon: null } && garden.Placed.All["lamp"].Shape is not null);

        events.Clear();
        check("A later map replaces the former one at once",
            await Place(second) && events.SequenceEqual(["replace", "new", "lamp2"]) &&
            garden.Placed.All.Keys.Order(StringComparer.Ordinal).SequenceEqual(["lamp2", "new"]));

        var catalog = $$"""{"assets":[{"id":"{{pine}}","file":"assets/pine.glb","sha256":"{{Convert.ToHexStringLower(SHA256.HashData(bytes))}}"}]}""";
        using var site = new ModelSiteStub(new(StringComparer.Ordinal)
        {
            ["assets/assets.json"] = Encoding.UTF8.GetBytes(catalog),
            ["assets/pine.glb"] = bytes,
        });
        using var http = new HttpClient(site) { BaseAddress = new Uri("http://site.test/") };
        var arrival = new TaskCompletionSource();
        library = new WorldModelLibrary { Http = http, Dress = (_, _) => arrival.Task };
        garden = new();
        events.Clear();
        var slow = Place("""[{"uid":"old","asset":"flora.pine","x":1,"z":0}]""");
        check("Nothing is placed while its model is on the way", !slow.IsCompleted && garden.Placed.All.Count == 0);
        var newer = await Place("""[{"uid":"lamp","asset":"prop.lantern","x":1,"z":0}]""");
        arrival.SetResult();
        check("A newer map cancels the one still loading",
            newer && !await slow && garden.Placed.All.Keys.SequenceEqual(["lamp"]) && !events.Contains("old"));
    }
}
