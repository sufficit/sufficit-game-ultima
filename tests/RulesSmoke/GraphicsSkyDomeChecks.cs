using System.Numerics;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsSkyDomeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const int width = WorldSkyPaint.Width, height = WorldSkyPaint.Height;
        var pixels = WorldSkyPaint.Pixels();
        int Red(int x, int y) => pixels[(y * width + x) * 4];
        check("The sky is deep blue at the zenith and pale at the nadir", Red(0, 0) is >= 48 and <= 50
            && Red(0, height - 1) is >= 212 and <= 214 && pixels[2] is >= 157 and <= 159);
        check("The sky's gradient passes its stops", Vector3.Distance(WorldSkyPaint.Gradient(.45f), new(122, 163, 204)) < .1f
            && Vector3.Distance(WorldSkyPaint.Gradient(.72f), new(182, 201, 220)) < .1f);
        check("Clouds only whiten the sky, near the horizon", Enumerable.Range(0, height).All(y =>
        {
            var clear = WorldSkyPaint.Gradient((y + .5f) / height).X;
            var rows = Enumerable.Range(0, width).Select(x => Red(x, y) - clear).ToArray();
            return rows.Min() > -1 && (y is >= 50 and <= 300 || rows.Max() < 1);
        }) && Enumerable.Range(60, 230).Any(y => Red(0, y) - WorldSkyPaint.Gradient((y + .5f) / height).X > 5
            || Red(width / 2, y) - WorldSkyPaint.Gradient((y + .5f) / height).X > 5));

        var dome = GraphicsSkyDome.Create("sky");
        var primitive = dome.Mesh!.Primitives[0];
        check("The sky's texture starts at the zenith", primitive.Positions.Zip(primitive.TexCoords[0]).All(p =>
            Math.Abs(p.First.Y / WorldSkyPaint.Radius - MathF.Cos(MathF.PI * p.Second.Y)) < .001f));
        check("The sky casts no shadow and takes no light", dome.ShadowMesh is { Primitives.Count: 0 }
            && primitive.Material is { Unlit: true, DoubleSided: true, Porosity: 0 });
        check("The painted sky stays 150 m from the eye", WorldSkyPaint.Radius == 150);
        check("The sky darkens with its level", WorldSkyPaint.Tint(1).X == 1
            && WorldSkyPaint.Tint(.12).X is > .005f and < .02f && WorldSkyPaint.Tint(.12).W == 1);
    }
}
