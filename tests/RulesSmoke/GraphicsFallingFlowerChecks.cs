using System.Numerics;
using Sufficit.Graphics;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsFallingFlowerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const double strength = .12, start = 3600;
        var flowers = new GraphicsFallingFlowers(new Scene(), "test-flowers", Vector3.One, 200, new Random(7));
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
        var center = flowers.RestingCenter;
        check("Flowers land downwind of the tree, on the ground",
            center.X * east - center.Z * north > 0 && new Vector2(center.X, center.Z).Length() > 1 && Math.Abs(center.Y) < .001);
        for (; time < 20 + GraphicsFallingFlowers.Rest + GraphicsFallingFlowers.Fade; time += .05)
            flowers.Advance(.05f, start + time, strength, (_, _) => 0);
        check("Fallen flowers disappear after a while", flowers is { Falling: 0, Resting: 0 });
        for (var i = 0; i < 250; i++) flowers.Shed(Vector3.Zero, 11);
        check("The pool reuses the oldest flowers", flowers.Falling == 200);
    }
}
