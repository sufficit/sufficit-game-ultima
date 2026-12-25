using Ultima.Terrain;

internal static class WorldSessionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var changed = new WorldSession();
        var untouched = new WorldSession();
        var otherGround = untouched.Ground;
        var otherMode = untouched.BuildTool.Mode;

        changed.Lighting.SetWeather(WorldWeather.Find("heavy-rain"), true);
        changed.BuildTool.Select("sculpt", "", 3, .5, "");
        changed.ShrubContacts.Add(new WorldShrubContact());
        changed.LampReceivers.SetLamps([1, 0, 2, 3, 1]);
        var lighting = changed.Lighting;
        var firstGround = changed.Ground;
        changed.ResetGround(authored: true);

        check("Resetting the ground of a world keeps its light and registered scenery",
            !ReferenceEquals(firstGround, changed.Ground) && ReferenceEquals(lighting, changed.Lighting) &&
            changed.ShrubContacts.Count == 1 && changed.LampReceivers.Count == 1);
        check("A second world side by side keeps its own ground, tool and scenery",
            ReferenceEquals(otherGround, untouched.Ground) && untouched.BuildTool.Mode == otherMode &&
            untouched.ShrubContacts.Count == 0 && untouched.LampReceivers.Count == 0);

        var rainy = new double[WorldLighting.FrameSize];
        var clear = new double[WorldLighting.FrameSize];
        changed.Lighting.Advance(0, 0, 16, 0, 0, rainy);
        untouched.Lighting.Advance(0, 0, 16, 0, 0, clear);
        check("The weather of one world does not reach the other", !rainy.AsSpan().SequenceEqual(clear));

        var before = untouched.Ground.BuildChunk(0, 0);
        var flat = changed.Ground.BuildChunk(0, 0);
        changed.Ground.Surface.SetEdits([0, 16, 16, 6, 2]);
        var edited = changed.Ground.BuildChunk(0, 0);
        check("Each world builds its own chunk meshes",
            !edited.AsSpan().SequenceEqual(flat) && untouched.Ground.BuildChunk(0, 0).AsSpan().SequenceEqual(before));

        var gardenRadar = WorldRadar.Tile(untouched.Ground.Surface, 16, 16);
        var levelRadar = WorldRadar.Tile(changed.Ground.Surface, 16, 16);
        changed.Ground.Surface.SetEdits([0, 16, 16, 12, 8]);
        check("The radar of each world reads its own ground",
            gardenRadar.Length == WorldHud.RadarSamples * WorldHud.RadarSamples * 4 &&
            !WorldRadar.Tile(changed.Ground.Surface, 16, 16).AsSpan().SequenceEqual(levelRadar) &&
            WorldRadar.Tile(untouched.Ground.Surface, 16, 16).AsSpan().SequenceEqual(gardenRadar));

        var editedWorld = new WorldSession();
        var height = untouched.Ground.Surface.Height(16, 16);
        var brush = editedWorld.Ground.ApplyEdit("{\"kind\":\"sculpt\",\"x\":16,\"z\":16,\"r\":6,\"dh\":2,\"rev\":1}");
        check("A server edit reshapes only the world that received it",
            brush.AsSpan().SequenceEqual([16d, 16, 6, 1]) && editedWorld.Ground.Edits.HasGeometry &&
            editedWorld.Ground.Surface.Height(16, 16) != height &&
            !untouched.Ground.Edits.HasGeometry && untouched.Ground.Surface.Height(16, 16) == height);
        check("An op that is not a surface edit leaves the ground alone",
            editedWorld.Ground.ApplyEdit("{\"kind\":\"place\",\"uid\":\"a\"}").Length == 0);
    }
}
