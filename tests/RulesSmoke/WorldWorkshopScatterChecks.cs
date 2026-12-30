using System.Text.Json;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// Models received in the game are scattered with no scene, page or graphics card.
internal static class WorldWorkshopScatterChecks
{
    internal static void Run(Action<string, bool> check) => RunAsync(check).GetAwaiter().GetResult();

    private static async Task RunAsync(Action<string, bool> check)
    {
        const string id = "workshop.tree";
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var bytes = File.ReadAllBytes(Path.Combine(root, "assets", "glb", "flora.pine.glb"));
        var surface = new TerrainSurface(flatHeight: 0);
        var library = new WorldModelLibrary();
        check("A model the game did not receive is not scattered", WorldWorkshopScatter.Plant(library, id, default, surface) is null);

        await library.RegisterAsync(id, bytes, .1);
        var plain = WorldWorkshopScatter.Plant(library, id, default, surface);
        check("A received model is scattered with the game's limits when nothing is asked",
            plain is not null && Same(plain.Copies, Expected(double.NaN, double.NaN, double.NaN, double.NaN)));
        check("Scattered copies of a received model keep their ids, reach and what they block",
            plain is { Id: id, IdPrefix: "catalog:glb-workshop.tree:" } && plain.Foot == library.Foot(id) && plain.Foot > 0 &&
            plain.Shape is not null == WorldObstacleRules.Label(id, true) is not null);

        using var asked = JsonDocument.Parse("""{"count":5,"minScale":0.5,"maxScale":0.75,"sink":0.1}""");
        check("Count, sizes and depth of a scatter can be asked for",
            WorldWorkshopScatter.Plant(library, id, asked.RootElement, surface) is { } sunk &&
            Same(sunk.Copies, Expected(5, .5, .75, .1)) && sunk.Foot == library.Foot(id));
        using var raised = JsonDocument.Parse("""{"count":5,"sink":-2}""");
        check("Copies raised on purpose keep their height",
            WorldWorkshopScatter.Plant(library, id, raised.RootElement, surface) is { Foot: 0 } high &&
            Same(high.Copies, Expected(5, double.NaN, double.NaN, -2)));

        check("A request without a model, or for one the game did not receive, scatters nothing",
            Ask("[]") is null && Ask("[null]") is null && Ask("""["workshop.other"]""") is null);
        check("A request that only names the model takes the game's limits",
            Ask("""["workshop.tree"]""") is { Id: id } named && Same(named.Copies, Expected(double.NaN, double.NaN, double.NaN, double.NaN)));
        check("A request passes its options on",
            Ask("""["workshop.tree",{"count":5,"minScale":0.5,"maxScale":0.75,"sink":0.1}]""") is { } optioned &&
            Same(optioned.Copies, Expected(5, .5, .75, .1)));

        WorldWorkshopScatter? Ask(string request)
        {
            using var json = JsonDocument.Parse(request);
            return WorldWorkshopScatter.Plant(library, json.RootElement, surface);
        }

        WorldScatterCopies Expected(double count, double minScale, double maxScale, double sink) =>
            WorldScatterCopies.Plant("workshop", id, [count, minScale, maxScale, double.NaN, double.NaN, sink, double.NaN],
                surface, WorldCast.Current.GuideX, WorldCast.Current.GuideZ);
    }

    private static bool Same(WorldScatterCopies copies, WorldScatterCopies expected) =>
        copies.Count > 0 && copies.Translations.AsSpan().SequenceEqual(expected.Translations) &&
        copies.Scales.AsSpan().SequenceEqual(expected.Scales) && copies.Rotations.AsSpan().SequenceEqual(expected.Rotations);
}
