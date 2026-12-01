using Ultima.Terrain;

internal static class WorldPlacementTransformChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var n = double.NaN;
        var defaults = WorldPlacementTransform.Resolve(n, n, n, n, n, n, n, n, n);
        check("A placement without parameters keeps unit scale, no turn and white",
            defaults.SequenceEqual([1, 1, 1, 0, 0xffffff]));
        var scaled = WorldPlacementTransform.Resolve(2, 1, 20, n, .01, n, -5, n, 2);
        check("Per-axis scales stay within 0.05 to 8 around the uniform scale and the server rotation is kept",
            scaled.SequenceEqual([8, 2, .05, 1, 0]));
        var tall = WorldPlacementTransform.Resolve(1, n, n, 3, n, 4, n, 9, 2);
        check("A height in metres overrides the vertical scale and the yaw stays within one turn",
            tall[1] == 2 && tall[3] == 2 * Math.PI && WorldPlacementTransform.Resolve(1, n, n, 3, n, 4, n, n, n)[1] == 3);
    }
}
