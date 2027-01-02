using System.Text.Json;
using Ultima.Terrain;

internal static class WorldCarveRoofLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var journal = new WorldEditJournal();
        var surface = new TerrainSurface();
        var drawn = new List<string>();
        var dropped = new List<string>();
        var visible = new Dictionary<string, bool>();
        var layer = new WorldCarveRoofLayer<string>(new WorldCarveRoofs(),
            roof =>
            {
                var name = $"{roof.Id}/{roof.Radius}";
                drawn.Add(name);
                visible[name] = true;
                return name;
            },
            (name, shown) => visible[name] = shown,
            name =>
            {
                dropped.Add(name);
                visible.Remove(name);
            });
        void Sync(string json)
        {
            drawn.Clear();
            dropped.Clear();
            using var edits = JsonDocument.Parse(json);
            journal.Replace(edits.RootElement);
            layer.Sync(journal.Carves, surface);
        }

        const string First = """{"kind":"carve","x":0,"z":0,"r":2,"y0":-3,"y1":-0.5,"rev":7}""";
        const string Second = """{"kind":"carve","x":0,"z":0,"r":3,"y0":-3,"y1":-0.5,"rev":8}""";
        const string Wider = """{"kind":"carve","x":0,"z":0,"r":4,"y0":-3,"y1":-0.5,"rev":8}""";
        Sync($"[{First}]");
        check("A closed excavation gets its roof drawn", drawn.SequenceEqual(["roof:7/2"]) && layer.Shown == 1);
        layer.Refresh(new HashSet<string> { "roof:7" });
        check("A collected roof is hidden and stays drawn", !visible["roof:7/2"] && layer.Shown == 0 && dropped.Count == 0);
        Sync($"[{First},{Second}]");
        check("A new excavation draws only its own roof", drawn.SequenceEqual(["roof:8/3"]) && dropped.Count == 0);
        check("A kept roof shows again until the next refresh", visible["roof:7/2"] && layer.Shown == 2);
        Sync($"[{First},{Wider}]");
        check("A changed roof is drawn again in place of the former",
            drawn.SequenceEqual(["roof:8/4"]) && dropped.SequenceEqual(["roof:8/3"]) && layer.Shown == 2);
        Sync("[]");
        check("Roofs leave with their excavations", drawn.Count == 0 && dropped.Count == 2 && visible.Count == 0 && layer.Shown == 0);
    }
}
