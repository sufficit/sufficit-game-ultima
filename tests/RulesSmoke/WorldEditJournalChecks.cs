using System.Text.Json;
using Ultima.Terrain;

internal static class WorldEditJournalChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var journal = new WorldEditJournal();
        using var first = JsonDocument.Parse("""
            [{"kind":"sculpt","x":1,"z":2,"r":3,"dh":0.5},
             {"kind":"paint","x":4,"z":5,"r":1.5,"mat":"water","rev":7},
             {"kind":"paint","x":0,"z":0,"r":2,"mat":"lava"},
             {"kind":"carve","x":10,"z":10,"r":2,"y0":-3,"y1":-1},
             {"kind":"tunnel","radius":1.2,"points":[{"x":0,"y":0,"z":0},{"x":4,"y":-1,"z":0}]},
             {"kind":"tunnel","radius":1,"points":[{"x":0,"y":0,"z":0}]},
             {"kind":"place","x":1,"z":1}]
            """);
        var dirty = journal.Replace(first.RootElement);
        check("The journal keeps sculpts, paints, carves and tunnels with two points and ignores other ops",
            dirty.Count == 5 && journal.HasGeometry && journal.HasTunnels && journal.Carves.Count == 1);
        check("Height edits and volumes reach the engine in its layouts",
            journal.EditValues().SequenceEqual([0, 1, 2, 3, .5, 1, 10, 10, 2, -3]) &&
            journal.VolumeValues().SequenceEqual([1.2, 2, 0, 0, 0, 4, -1, 0]));
        check("Paints map to palette materials and collected water no longer paints",
            journal.PaintValues(new HashSet<string>()).SequenceEqual([4, 5, 1.5, 5]) &&
            journal.PaintValues(new HashSet<string> { "water:7" }).Length == 0);

        check("Collected water leaves the water surfaces",
            journal.Water(new HashSet<string>()).Single().R == 1.5 && !journal.Water(new HashSet<string> { "water:7" }).Any());
        var ground = new WorldGround(authored: true);
        ground.ReplaceEdits("""[{"kind":"paint","x":4,"z":5,"r":3,"mat":"water","rev":7}]""");
        var before = ground.Palette.MaterialLabel(4, 0, 5);
        ground.SyncPaints(new HashSet<string>());
        var painted = ground.Palette.MaterialLabel(4, 0, 5);
        ground.SyncPaints(new HashSet<string> { "water:7" });
        check("Painted water colors the ground until it is collected",
            painted == "Água" && before != painted && ground.Palette.MaterialLabel(4, 0, 5) == before);

        using var second = JsonDocument.Parse("""[{"kind":"paint","x":-1.5,"z":0.25,"r":2,"mat":"water"}]""");
        var replaced = journal.Replace(second.RootElement);
        check("Replacing dirties the removed and the added edits, and resource ids follow JavaScript formatting",
            replaced.Count == 6 && !journal.HasGeometry && !journal.HasTunnels &&
            WorldEditOp.Parse(second.RootElement[0])!.ResourceId("water") == "water:-1.5,0.25,2" &&
            journal.WaterPaintsJson().Contains("\"mat\":\"water\""));

        using var clearing = JsonDocument.Parse("""[{"kind":"paint","x":0,"z":0,"r":5,"mat":"grass","clear":true},{"kind":"paint","x":20,"z":0,"r":5,"mat":"grass"}]""");
        var cleared = new WorldEditJournal();
        cleared.Replace(clearing.RootElement);
        check("Only a paint marked as clear hides the scattered scenery under it",
            cleared.CutsScenery(3, 3) && !cleared.CutsScenery(5, 1) && !cleared.CutsScenery(20, 0));

        const string hill = """{"kind":"sculpt","x":1,"z":2,"r":3,"dh":0.5}""", sand = """{"kind":"paint","x":4,"z":5,"r":2,"mat":"sand"}""",
            rock = """{"kind":"paint","x":5,"z":5,"r":2,"mat":"rock"}""", snow = """{"kind":"paint","x":9,"z":9,"r":1,"mat":"snow"}""";
        var reloaded = new WorldGround(authored: true);
        reloaded.ReplaceEdits($"[{hill},{sand},{rock}]");
        check("Reloading the same map dirties nothing and keeps its edits",
            reloaded.ReplaceEdits($"[{hill},{sand},{rock}]").Length == 0 && reloaded.Edits.HasGeometry &&
            reloaded.Edits.PaintValues(new HashSet<string>()).Length == 8);
        check("A reloaded map dirties only the edit added or removed",
            reloaded.ReplaceEdits($"[{hill},{sand},{rock},{snow}]").SequenceEqual([9, 9, 1, 0]) &&
            reloaded.ReplaceEdits($"[{hill},{rock},{snow}]").SequenceEqual([4, 5, 2, 0]));
        check("Paints that change order are dirty, because the last one covers the others",
            reloaded.ReplaceEdits($"[{hill},{snow},{rock}]").Length == 16);
        check("An emptied map dirties every edit it had",
            reloaded.ReplaceEdits("[]").Length == 12 && !reloaded.Edits.HasGeometry);

        check("An edit touches chunks within half a chunk, its radius and the texture margin",
            WorldEditJournal.TouchesChunk(0, 0, 17.9, 0, 0) && !WorldEditJournal.TouchesChunk(0, 0, 18, 0, 0) &&
            !WorldEditJournal.TouchesChunk(1, 0, 0, 0, 1) && WorldEditJournal.TouchesChunk(1, 0, 0, 0, 14.1) &&
            !WorldEditJournal.TouchesChunk(0, 0, double.NaN, 0, 1));
    }
}
