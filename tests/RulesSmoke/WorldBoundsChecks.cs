using Ultima.Terrain;

// The edge of the world is decided with no scene, page or graphics card.
internal static class WorldBoundsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("The world reaches 400 m from its centre", WorldBounds.Half == 400);
        check("The edge itself belongs to the world", WorldBounds.Contains(400, -400) && WorldBounds.Contains(-400, 400));
        check("A point past either edge is outside", !WorldBounds.Contains(400.001, 0) && !WorldBounds.Contains(0, -400.001));
        check("A broken coordinate is outside", !WorldBounds.Contains(double.NaN, 0) && !WorldBounds.Contains(0, double.PositiveInfinity));
        check("A saved pose follows the same edge", PlayerPoseRecord.Valid(400, -400, 0) && !PlayerPoseRecord.Valid(400.001, 0, 0) &&
            !PlayerPoseRecord.Valid(0, double.NaN, 0));
    }
}
