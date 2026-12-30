using System.Numerics;
using Ultima.Terrain;

// Hair finds its roots with no scene, page or graphics card.
internal static class WorldHairRootsChecks
{
    // Two flat triangles at the crown; the one on the left is three times as large.
    private static readonly Vector3[] Crown =
        [new(-.03f, 1.69f, .04f), new(0, 1.69f, .04f), new(-.03f, 1.69f, .06f), new(.01f, 1.69f, .04f), new(0, 1.69f, .06f)];

    internal static void Run(Action<string, bool> check)
    {
        check("the hairline is higher at the forehead than at the nape",
            Near(WorldHairRoots.Hairline(0), 1.04f) && Near(WorldHairRoots.Hairline(MathF.PI), 1.89f));
        check("the crown is the top of the scalp", Near(WorldHairRoots.Coordinates(new(0, 1.691f, .052f)).Latitude, 0));

        var roots = WorldHairRoots.Find(Crown, [0, 1, 2, 1, 3, 4], coily: false)!;
        var strands = Enumerable.Range(0, 1000).Select(roots.At).ToArray();
        check("every root lies on the skin", strands.All(s => Near(s.Root.Y, 1.69f) &&
            s.Root.X is >= -.0301f and <= .0101f && s.Root.Z is >= .0399f and <= .0601f));
        check("a larger face takes more roots", strands.Count(s => s.Root.X < 0) is > 740 and < 760);
        var turned = WorldHairRoots.Find(Crown, [0, 2, 1, 1, 4, 3], coily: false)!;
        check("roots point outward however the skin is wound",
            strands.All(s => Near(s.Normal.Y, 1)) && Near(turned.At(0).Normal.Y, 1) && Near(turned.At(1).Normal.Y, 1));
        check("a strand always has the same root", roots.At(7) == roots.At(7) && roots.At(7) != roots.At(8));

        check("no hair grows on the face", Patch(1.6f, .15f, false) is null && Patch(1.6f, .15f, true) is null);
        check("hair grows at the back of the head but not on the neck",
            Patch(1.6f, -.048f, false) is not null && Patch(1.6f, -.048f, true) is not null && Patch(1.4f, -.048f, false) is null);
    }

    private static WorldHairRoots? Patch(float y, float z, bool coily) =>
        WorldHairRoots.Find([new(-.005f, y, z), new(.005f, y, z), new(0, y + .01f, z)], [0, 1, 2], coily);

    private static bool Near(float value, float expected) => MathF.Abs(value - expected) < 1e-4f;
}
