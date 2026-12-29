using System.Security.Cryptography;
using System.Text;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// The standard scenery loads and is planted with no scene, page or graphics card.
internal static class WorldSceneryModelChecks
{
    internal static void Run(Action<string, bool> check) => RunAsync(check).GetAwaiter().GetResult();

    private static async Task RunAsync(Action<string, bool> check)
    {
        const string pine = "flora.pine", fern = "flora.fern", unknown = "flora.unknown";
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        byte[] Model(string id) => File.ReadAllBytes(Path.Combine(root, "assets", "glb", id + ".glb"));
        string Entry(string id) =>
            $$"""{"id":"{{id}}","file":"assets/{{id}}.glb","sha256":"{{Convert.ToHexStringLower(SHA256.HashData(Model(id)))}}"}""";
        using var site = new ModelSiteStub(new(StringComparer.Ordinal)
        {
            ["assets/assets.json"] = Encoding.UTF8.GetBytes("{\"assets\":[" + Entry(pine) + "," + Entry(fern) + "]}"),
            ["assets/flora.pine.glb"] = Model(pine),
            ["assets/flora.fern.glb"] = Model(fern),
        });
        using var http = new HttpClient(site) { BaseAddress = new Uri("http://site.test/") };
        var library = new WorldModelLibrary { Http = http };
        var surface = new TerrainSurface(flatHeight: 0);
        double[] settings = [12, 1, 1.2, 15, .4, 0, 6];
        var garden = WorldContent.Current;
        List<WorldSceneryModel> planted = [];
        var early = false;
        try
        {
            WorldContent.Use(garden with
            {
                Scenery = garden.Scenery with
                {
                    Standard = [unknown, pine, fern],
                    Instances = new() { [unknown] = settings, [pine] = settings, [fern] = settings },
                },
            });
            await WorldSceneryModel.PlantStandardAsync(library, surface, model =>
            {
                if (model.Id == pine) early = !site.Requests.ContainsKey("assets/flora.fern.glb");
                planted.Add(model);
            });
        }
        finally { WorldContent.Use(garden); }

        check("The standard scenery is planted in catalog order, without the models that are missing",
            planted.Select(model => model.Id).SequenceEqual([pine, fern]));
        check("Each model is planted before the next file is requested", early);
        var expected = WorldScatterCopies.Plant("instances", "glb-" + pine, settings, surface, garden.Cast.GuideX, garden.Cast.GuideZ);
        check("Planted scenery keeps its seed, resource ids, shape and reach",
            planted[0] is var first && first.IdPrefix == "catalog:glb-flora.pine:" && first.Mesh.Name == "glb-flora.pine" &&
            first.Shape is not null && first.Foot == library.Foot(pine) && first.Copies.Count > 0 &&
            first.Copies.Translations.AsSpan().SequenceEqual(expected.Translations));
    }
}
