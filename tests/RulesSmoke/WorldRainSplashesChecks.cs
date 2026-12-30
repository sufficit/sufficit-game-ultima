using System.Numerics;
using Ultima.Terrain;

// Drops break on the nearest plants while it rains, with no scene or graphics card.
internal static class WorldRainSplashesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var row = new WorldScatterSet("fern:", "flora.fern", [.. Enumerable.Range(1, 6).Select(x => new Vector3(x, 0, 0))], [], []);
        var splashes = new WorldRainSplashes();
        splashes.Register(row, [Vector3.UnitY], Vector3.Zero, 1);
        check("Light rain breaks on no plant", Play(splashes, 0, WorldRainSplashes.Threshold, Vector3.Zero).Count == 0);
        var near = Play(splashes, 10, 1, Vector3.Zero);
        check("Drops break on the four nearest plants only", near.Select(splash => splash.Position.X).Distinct().Order().SequenceEqual([1f, 2f, 3f, 4f]));
        check("A splash on a small plant keeps the smallest size", near.All(splash => splash.Size == .035f));
        check("Drops do not break on plants out of reach", Play(splashes, 20, 1, new(100, 0, 0)).Count == 0);
        row.Refresh((x, _, _, _) => x < 3);
        check("A collected plant leaves its drops to the next ones",
            Play(splashes, 30, 1, Vector3.Zero).Select(splash => splash.Position.X).Distinct().Order().SequenceEqual([3f, 4f, 5f, 6f]));
        for (var i = 0; i < 60 && splashes.Visible == 0; i++) splashes.Advance(40 + i * .05, 1, Vector3.Zero);
        var before = splashes.Visible;
        splashes.Advance(44, 0, Vector3.Zero);
        check("Splashes end with the rain", before > 0 && splashes.Visible == 0);

        var turned = new WorldScatterSet("bush:", "flora.bush", [new(5, 0, 0)],
            [Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2)], [new(2, 2, 2)]);
        var one = new WorldRainSplashes();
        one.Register(turned, [new(0, 1, 1)], Vector3.Zero, 10);
        var placed = Play(one, 0, 1, Vector3.Zero);
        check("A splash follows the place, turn and size of the plant", placed.Count > 0 && placed.All(splash =>
            Vector3.Distance(splash.Position, new(7, 2, 0)) < .001f && splash.Size is > .279f and < .6f));

        var bare = new WorldRainSplashes();
        bare.Register(row, [], Vector3.Zero, 1);
        check("A plant no drop reaches takes no splashes", Play(bare, 0, 1, Vector3.Zero).Count == 0);
    }

    // Three seconds of rain, longer than every splash takes to come back.
    private static List<(Vector3 Position, float Size)> Play(WorldRainSplashes splashes, double from, float rain, Vector3 eye)
    {
        var seen = new List<(Vector3, float)>();
        for (var frame = 0; frame < 60; frame++)
        {
            splashes.Advance(from + frame * .05, rain, eye);
            for (var i = 0; i < WorldRainSplashes.Capacity; i++)
                if (splashes.IsShown(i)) seen.Add((splashes.Position(i), splashes.Size(i)));
        }
        return seen;
    }
}
