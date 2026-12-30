using System.Numerics;
using Ultima.Terrain;

// Falling flowers are moved with no scene, page or graphics card.
internal static class WorldFallingFlowersChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const double strength = .12, start = 3600;
        var flowers = new WorldFallingFlowers(200, new Random(7));
        for (var i = 0; i < 150; i++) flowers.Shed(Vector3.Zero, 11);
        check("Shed flowers start in the air", flowers is { Falling: 150, Resting: 0 });
        double east = 0, north = 0, time = 0;
        for (; time < 20; time += .05)
        {
            flowers.Advance(.05f, start + time, strength, (_, _) => 0);
            if (time >= 6) continue;
            var wind = WorldWind.At(0, 0, start + time, strength);
            (east, north) = (east + wind.East, north + wind.North);
        }
        check("Every shed flower lands", flowers is { Falling: 0, Resting: 150 });
        var center = Vector3.Zero;
        for (var i = 0; i < 150; i++) center += flowers.Position(i) / 150;
        check("Flowers land downwind of the tree, on the ground",
            center.X * east + center.Z * north > 0 && new Vector2(center.X, center.Z).Length() > 1 && Math.Abs(center.Y) < .001);
        for (var i = 0; i < 200; i++) flowers.TakeChange(i);
        flowers.Advance(.05f, start + time, strength, (_, _) => 0);
        check("Flowers at rest have nothing new to draw", !Enumerable.Range(0, 200).Any(flowers.TakeChange));
        for (; time < 20 + WorldFallingFlowers.Rest + WorldFallingFlowers.Fade; time += .05)
            flowers.Advance(.05f, start + time, strength, (_, _) => 0);
        check("Fallen flowers disappear after a while", flowers is { Falling: 0, Resting: 0 } && !flowers.Visible(0) && flowers.TakeChange(0));
        for (var i = 0; i < 250; i++) flowers.Shed(Vector3.Zero, 11);
        check("The pool reuses the oldest flowers", flowers.Falling == 200);

        var carpet = new WorldFallingFlowers(100, new Random(3));
        carpet.Carpet(new(5, 9, -4), 11, 40, start, strength, (_, _) => 2);
        check("A tree starts with flowers on the ground around it", carpet is { Falling: 0, Resting: 40 }
            && Enumerable.Range(0, 40).All(i => carpet.Position(i).Y == 2));
        check("Stronger wind takes more flowers, up to a limit", WorldFallingFlowers.ShedRate((4, 0)) > WorldFallingFlowers.ShedRate((0, 0))
            && WorldFallingFlowers.ShedRate((90, 0)) == WorldFallingFlowers.ShedRate((0, 50)));
    }
}
