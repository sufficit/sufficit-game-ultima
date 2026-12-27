using Ultima.Terrain;

/// <summary>The heights of a chunk sampled over several frames build the same mesh as the ones sampled at once.</summary>
internal static class TerrainHeightsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface();
        var slow = new TerrainMesh.Heights(surface, 3, -2);
        var frames = 0;
        for (; !slow.Ready && frames < 100; frames++)
        {
            slow.Advance(8);
            // Another chunk built at once in between must not disturb the one in progress.
            if (frames == 4) TerrainMesh.Build(surface, 0, 0);
        }
        check("Chunk heights sampled over nine frames build the same chunk, byte for byte", frames == 9 && Same(surface, slow));

        var stale = new TerrainMesh.Heights(surface, 0, 0);
        stale.Advance(40);
        surface.AddDig(0, 0);
        check("A dig between frames restarts the sampled chunk heights", Same(surface, stale));
    }

    private static bool Same(TerrainSurface surface, TerrainMesh.Heights sampled) =>
        TerrainMesh.Build(surface, sampled).AsSpan().SequenceEqual(TerrainMesh.Build(surface, sampled.X, sampled.Z));
}
