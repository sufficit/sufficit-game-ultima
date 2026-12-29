using System.Runtime.InteropServices;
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

        var spent = new TerrainMesh.Heights(surface, 3, -2);
        for (frames = 0; !spent.Ready && frames < 200; frames++) spent.Advance(8, 0);
        check("Chunk heights out of time still take one row a frame and build the same chunk",
            frames == TerrainMesh.Heights.Side && Same(surface, spent));
        var ample = new TerrainMesh.Heights(surface, 3, -2);
        for (frames = 0; !ample.Ready && frames < 100; frames++) ample.Advance(8, double.MaxValue);
        check("Chunk heights within their time take all the rows of a frame", frames == 9 && Same(surface, ample));

        var stale = new TerrainMesh.Heights(surface, 0, 0);
        stale.Advance(40);
        surface.AddDig(0, 0);
        check("A dig between frames restarts the sampled chunk heights", Same(surface, stale));

        // A trench across the chunk, one brush over its edge and a carve: refined and transition cells of every kind.
        var dug = new TerrainSurface();
        dug.SetEdits([0, -20, -20, 5, -1.5, 0, -25, -25, 5, -1.5, 0, -45, -45, 5, -1.5, 1, -30, -20, 4, -2]);
        var fine = new TerrainMesh.Heights(dug, -1, -1);
        for (frames = 0; !fine.Ready && frames < 200; frames++) fine.Advance(8);
        check("The fine samples of an excavated chunk are spread over more frames", fine.Ready && frames is > 12 and < 200);
        check("An excavated chunk sampled over frames builds the same chunk, byte for byte", Same(dug, fine));
        var fineSpent = new TerrainMesh.Heights(dug, -1, -1);
        for (frames = 0; !fineSpent.Ready && frames < 2000; frames++) fineSpent.Advance(8, 0);
        check("An excavated chunk out of time every frame builds the same chunk, byte for byte",
            fineSpent.Ready && Same(dug, fineSpent));
        check("Every vertex of an excavated chunk has the height and normal of the surface", OnSurface(dug, fine));
    }

    // Reads the surface directly for each vertex, apart from the samples the mesh shares between them.
    private static bool OnSurface(TerrainSurface surface, TerrainMesh.Heights sampled)
    {
        const double step = TerrainSurface.Step;
        var bytes = TerrainMesh.Build(surface, sampled);
        var count = MemoryMarshal.Cast<byte, int>(bytes)[0];
        var values = MemoryMarshal.Cast<byte, float>(bytes.AsSpan())[3..];
        for (var i = 0; i < count; i++)
        {
            double x = values[i * 3], z = values[i * 3 + 2];
            var dx = surface.Height(x + step, z) - surface.Height(x - step, z);
            var dz = surface.Height(x, z + step) - surface.Height(x, z - step);
            var length = Math.Sqrt(dx * dx + 4 * step * step + dz * dz);
            var normal = values.Slice((count + i) * 3, 3);
            if (values[i * 3 + 1] != (float)surface.Height(x, z) || normal[0] != (float)(-dx / length) ||
                normal[1] != (float)(2 * step / length) || normal[2] != (float)(-dz / length)) return false;
        }
        return count > 65 * 65;
    }

    private static bool Same(TerrainSurface surface, TerrainMesh.Heights sampled) =>
        TerrainMesh.Build(surface, sampled).AsSpan().SequenceEqual(TerrainMesh.Build(surface, sampled.X, sampled.Z));
}
