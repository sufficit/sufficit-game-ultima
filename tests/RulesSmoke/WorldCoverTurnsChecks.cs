using Ultima.Terrain;

// The engine gives each layer of grass its turn and reads the menu with no scene, page or graphics card.
internal static class WorldCoverTurnsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const int near = WorldCoverTurns.Near, lawn = WorldCoverTurns.Lawn, far = WorldCoverTurns.Far;
        var asked = new List<int>();
        var builder = -1;
        var turns = new WorldCoverTurns(layer =>
        {
            asked.Add(layer);
            return layer == builder;
        });
        bool Asks(int frame, bool hasLawn, int builds, params int[] expected)
        {
            asked.Clear();
            builder = builds;
            turns.Advance(frame, hasLawn);
            return asked.SequenceEqual(expected);
        }

        check("Every layer of cover advances when none builds",
            Asks(1, true, -1, lawn, near, far) && Asks(2, true, -1, near, lawn, far));
        check("A frame stops at the first layer that builds a tile",
            Asks(1, true, lawn, lawn) && Asks(1, true, near, lawn, near) &&
            Asks(2, true, near, near) && Asks(2, true, lawn, near, lawn));
        check("Without a planted lawn only the near and far grass advance",
            Asks(1, false, -1, near, far) && Asks(2, false, -1, near, far) && Asks(1, false, near, near));

        var options = new WorldCoverOptions("human");
        var first = options.Values;
        check("The same grass options keep the values worked out", !options.Choose(50, 100) && ReferenceEquals(first, options.Values));
        check("A new grass distance keeps the tiles built", !options.Choose(50, 50) && options.Values[0] < first[0]);
        check("A new grass density drops the tiles built", options.Choose(100, 50) && options.Values[2] > first[2]);
    }
}
