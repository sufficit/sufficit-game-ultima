using Ultima.Terrain;

/// <summary>How a label turns to the eye.</summary>
internal static class WorldLabelTurnChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(float a, float b) => Math.Abs(a - b) < 1e-5f;

        check("A label with the eye in front of it does not turn", Near(WorldLabelTurn.Yaw(2, 9, 2, 4), 0));
        check("A label turns a quarter to an eye at either side",
            Near(WorldLabelTurn.Yaw(5, 4, 2, 4), MathF.PI / 2) && Near(WorldLabelTurn.Yaw(-1, 4, 2, 4), -MathF.PI / 2));
        var yaw = WorldLabelTurn.Yaw(7, -3, 2, 4);
        var length = MathF.Sqrt(5 * 5 + 7 * 7);
        check("The front of a turned label points at the eye",
            Near(MathF.Sin(yaw), 5 / length) && Near(MathF.Cos(yaw), -7 / length));
    }
}
