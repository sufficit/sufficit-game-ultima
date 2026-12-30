using System.Numerics;
using Ultima.Terrain;

// Coily hair takes its shape with no scene, page or graphics card.
internal static class WorldCoilyCurlsChecks
{
    private static readonly float[] Stations = [0, .045f, .28f, .52f, .76f, 1];

    internal static void Run(Action<string, bool> check)
    {
        check("the coily hairline closes at the nape",
            Near(WorldCoilyScalp.Setback(-MathF.PI, 0), 1.83f) && Near(WorldCoilyScalp.Setback(MathF.PI, 0), 1.83f));
        check("the coily hairline is higher at the forehead than at the nape",
            WorldCoilyScalp.Setback(0, 1) < WorldCoilyScalp.Setback(MathF.PI, 1));
        check("coily hair is absent at its edge and full inside it",
            WorldCoilyScalp.Density(-.1f) == 0 && Near(WorldCoilyScalp.Density(.085f), .5f) && WorldCoilyScalp.Density(.3f) == 1);

        var curl = Curl(bob: false, regrowth: false);
        check("a curl keeps its root points", curl[0] == Vector3.Zero && curl[1] == Vector3.UnitY);
        check("a curl leaves the scalp and stays short", curl[^1].Length() is > .01f and < .12f);
        check("a curl has the same shape every time", curl.AsSpan().SequenceEqual(Curl(bob: false, regrowth: false)));
        check("new growth is shorter than a grown curl", Curl(bob: false, regrowth: true)[^1].Length() < curl[^1].Length());
        check("a bob hangs lower at the nape", Curl(bob: true, regrowth: false)[^1].Y < curl[^1].Y);
    }

    // A lock at the nape: the first two points belong to the caller.
    private static Vector3[] Curl(bool bob, bool regrowth)
    {
        const float azimuth = 3.06f, latitude = 1.6f;
        var (side, front) = MathF.SinCos(azimuth);
        var (width, high) = MathF.SinCos(latitude);
        var points = new Vector3[Stations.Length];
        points[1] = Vector3.UnitY;
        WorldCoilyGuides.Shape(points, Stations, Vector3.Zero, new Vector3(side * width, high, front * width),
            azimuth, latitude, variation: .5f, grouping: .5f, lengthScale: regrowth ? .2f : 1, setback: .3f,
            oil: .3f, dryness: .3f, bob, regrowth);
        return points;
    }

    private static bool Near(float a, float b) => MathF.Abs(a - b) < .0001f;
}
