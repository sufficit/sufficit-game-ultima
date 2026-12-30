using System.Numerics;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsMoonChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Vector3[] suns = [Vector3.UnitY, -Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ,
            Vector3.Normalize(new(.3f, -.9f, .2f)), Vector3.Normalize(new(-.6f, .1f, .7f)), Vector3.Normalize(new(.001f, -1, 0))];
        check("The moon turns its lit pole to the sun", suns.All(sun =>
            Vector3.Distance(Vector3.Transform(Vector3.UnitY, WorldMoonPhase.Facing(sun)), sun) < .003f));

        var pixels = WorldMoonPhase.Pixels();
        check("The moon is bright at the lit pole and dark on the far half", pixels[0] > 250
            && Enumerable.Range(WorldMoonPhase.Shades / 2, WorldMoonPhase.Shades / 2).All(i => pixels[i * 4] < 45)
            && Enumerable.Range(1, WorldMoonPhase.Shades - 1).All(i => pixels[i * 4] <= pixels[(i - 1) * 4]));

        // The lit pole must be V 0 of the mesh, or the phase would show inverted.
        var primitive = GraphicsMoon.Create("moon", .96f, Vector3.One, 3).Mesh!.Primitives[0];
        check("The moon's texture starts at the lit pole", primitive.Positions.Zip(primitive.TexCoords[0]).All(p =>
            Math.Abs(p.First.Y / .48f - MathF.Cos(MathF.PI * p.Second.Y)) < .001f));

        // Lit share of the disc seen from the ground: new moon by the sun, half at a right angle, full opposite it.
        static double Seen(Vector3 moon, Vector3 sun)
        {
            var back = Quaternion.Inverse(WorldMoonPhase.Facing(sun));
            var side = Vector3.Normalize(Vector3.Cross(moon, Math.Abs(moon.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
            var up = Vector3.Cross(side, moon);
            int lit = 0, all = 0;
            for (var x = -.95f; x < 1; x += .1f)
                for (var y = -.95f; y < 1; y += .1f)
                {
                    if (x * x + y * y >= 1) continue;
                    var normal = side * x + up * y - moon * MathF.Sqrt(1 - x * x - y * y);
                    all++;
                    if (Vector3.Transform(normal, back).Y > 0) lit++;
                }
            return (double)lit / all;
        }
        check("The moon shows new, half and full phases", Seen(Vector3.UnitX, Vector3.UnitX) < .01
            && Math.Abs(Seen(Vector3.UnitX, Vector3.UnitZ) - .5) < .05 && Seen(Vector3.UnitX, -Vector3.UnitX) > .99);
    }
}
