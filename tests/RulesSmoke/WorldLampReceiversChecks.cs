using Ultima.Terrain;

internal static class WorldLampReceiversChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var receivers = new WorldLampReceivers();
        // Six lamps along x at z = 1, pole 1.4 m, unit scale.
        double[] lamps = [];
        foreach (var x in new double[] { 0, 2, 4, 28, 30, 32 }) lamps = [.. lamps, x, 0, 1, 1.4, 1];
        var positions = receivers.SetLamps(lamps);
        check("Lamp lights sit 0.17 m above the scaled pole", positions.Length == 18 && Math.Abs(positions[1] - 1.57) < 1e-12);

        // Two terrain chunks and one small object near the far lamps.
        var pairs = receivers.Assign([-16, -1, 16, 2, 1, 16, -1, 48, 2, 1, 30, -1, 31, 2, 0]);
        int Count(int mesh) { var n = 0; for (var i = 0; i < pairs.Length; i += 2) if (pairs[i] == mesh) n++; return n; }
        check("Each chunk takes the lamps within reach and an object keeps its two closest",
            Count(0) == 3 && Count(1) == 3 && Count(2) == 2 && pairs[^4..].SequenceEqual(new[] { 2, 4, 2, 5 }));

        var crowded = new WorldLampReceivers();
        crowded.SetLamps([0, 0, 0, 1.4, 1, 2, 0, 0, 1.4, 1, 4, 0, 0, 1.4, 1]);
        var objectPairs = crowded.Assign([-1, -1, 1, 2, 0]);
        check("A crowded receiver keeps its closest lamp slots", objectPairs.SequenceEqual([0, 0, 0, 1]));
        check("Meshes beyond every lamp range get no light", crowded.Assign([100, 100, 101, 101, 1]).Length == 0);
    }
}
