using Ultima.Terrain;

// The engine keeps the ground chunks around the player with no scene, page or graphics card.
internal static class WorldChunkLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround();
        var parts = new WorldFrameParts(WorldChunkPainter.PartNames);
        parts.Begin();
        var log = new List<string>();
        var drawn = 0;
        var painted = false;
        var layer = new WorldChunkLayer<string>((chunk, paint) =>
        {
            painted = paint is not null;
            var name = $"{chunk.X},{chunk.Z}#{drawn++}";
            log.Add("build " + name);
            return name;
        }, name => log.Add("drop " + name), chunk => log.Add($"built {chunk.X},{chunk.Z}"));
        bool Advance(double x = 0, bool whole = false) => layer.Advance(ground, x, 0, tiles: false, lawn: false, parts, whole);

        check("The ground starts with the player's chunk", Advance(whole: true) && log.SequenceEqual(["build 0,0#0", "built 0,0"]));
        while (Advance(whole: true)) { }
        check("The whole window is built once", layer.Chunks.Count == 25 && drawn == 25 && !layer.Painting);

        log.Clear();
        layer.Edit([0, 0, 1, 1], gradual: false);
        Advance();
        check("An edited chunk is replaced at once, and the old one leaves after the new one is drawn",
            log.SequenceEqual(["build 0,0#25", "drop 0,0#0", "built 0,0"]) && !painted);
        while (Advance()) { }

        log.Clear();
        layer.Edit([0, 0, 1, 1], gradual: true);
        var working = Advance();
        check("A chunk painted again keeps the old one meanwhile", working && layer.Painting && log.Count == 0);
        while (Advance()) { }
        check("A chunk painted again is replaced once its paint is ready",
            painted && !layer.Painting && log.Count >= 3 && log[1] == "drop 0,0#25");

        log.Clear();
        var before = drawn;
        Advance(TerrainSurface.Chunk * 4);
        check("Chunks left behind are dropped", log.Count(line => line.StartsWith("drop ")) == 15 &&
            layer.Chunks.Keys.All(chunk => chunk.X >= 1) && drawn <= before + 1);
        check("Ground without tunnels reports none", !layer.HasTunnel((1, 0)));
    }
}
