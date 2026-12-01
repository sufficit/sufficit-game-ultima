using Ultima.Terrain;

internal static class WorldCanopyBendChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // Two instances turned a quarter and a sixth, wind blowing east at 4 m/s and north at 2 m/s.
        double[] states = [4, 0, Math.PI / 2, 30, 0, 0, 0, 0, 0, 0, 0, 2, Math.PI / 3, 35, -3, 0, 0, 0, 0, 0];
        for (var i = 0; i < 30; i++) WorldCanopyBend.Advance(states, 1 + i * .05, .05, 0, 0, 50);
        static (double East, double North) World(double x, double z, double yaw) =>
            (x * Math.Cos(yaw) + z * Math.Sin(yaw), z * Math.Cos(yaw) - x * Math.Sin(yaw));
        var first = World(states[5], states[6], Math.PI / 2);
        var second = World(states[15], states[16], Math.PI / 3);
        check("Leaf bend follows the local wind through any model yaw",
            first.East > .6 && Math.Abs(first.North) < 1e-9 && second.North > .3 && Math.Abs(second.East) < 1e-9 &&
            states[7] > 0 && states[8] == 1);

        var bendBefore = states[5];
        for (var i = 0; i < 30; i++) WorldCanopyBend.Advance(states, 3 + i * .05, .05, 500, 0, 50);
        check("Far away the flutter fades while the overall bend stays", states[8] == 0 && Math.Abs(states[5] - bendBefore) < .01);

        states[0] = states[1] = states[10] = states[11] = 0;
        for (var i = 0; i < 40; i++) WorldCanopyBend.Advance(states, 6 + i * .05, .05, 0, 0, 50);
        check("Without wind the bend eases back to rest", Math.Sqrt(states[5] * states[5] + states[6] * states[6]) < .001);
    }
}
