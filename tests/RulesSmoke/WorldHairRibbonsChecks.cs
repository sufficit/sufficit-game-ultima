using System.Numerics;
using Ultima.Terrain;

// Hair strands are built with no scene, page or graphics card.
internal static class WorldHairRibbonsChecks
{
    private const int Phases = 64;
    private static readonly Vector3[] Crown = [new(0, 1.69f, .05f), new(.03f, 1.69f, .05f), new(0, 1.69f, .08f)];

    internal static void Run(Action<string, bool> check)
    {
        var plain = Build(Style(), 0, 8);
        check("each pattern has its own number of points",
            Sized(plain, 9, 21) && Sized(Build(Style("wavy"), 0, 8), 19, 51) &&
            Sized(Build(Style("curly"), 0, 8), 31, 87) && Sized(Build(Style("coily"), 0, 8), 43, 123));
        check("only coily hair carries the direction of its fibres",
            plain.Tangents is null && Build(Style("coily"), 0, 8).Tangents is { Length: 8 * 43 });
        check("a strand starts under the skin and leaves through it",
            Near(Middle(plain, 0).Y, 1.6893f) && Near(Middle(plain, 2).Y, 1.69125f));
        check("a strand is as thin as real hair",
            Enumerable.Range(0, 8).All(i => Vector3.Distance(plain.Positions[i * 9], plain.Positions[i * 9 + 1]) is > 24e-6f and < 126e-6f));
        check("a strand is held at the root and freer toward the tip",
            Enumerable.Range(0, 4).All(i => plain.Weights[i] == Vector4.UnitX) && plain.Weights[8].X < plain.Weights[4].X);
        check("the weights are never negative and sum to one",
            Build(Style("curly", dryness: 1), 0, 64).Weights.All(w =>
                Near(w.X + w.Y + w.Z + w.W, 1) && w.X > -1e-5f && w.Y >= 0 && w.Z >= 0 && w.W >= 0));
        var alone = Build(Style(), 5, 1);
        check("a strand is the same in any batch",
            alone.Positions.SequenceEqual(plain.Positions.Skip(45).Take(9)) && alone.Strands[0] == plain.Strands[5] &&
            plain.Strands.All(strand => strand.Phase is >= 0 and < Phases));
        check("oil darkens the root and dryness pales the tip",
            Near(Build(Style(oil: 1), 0, 1).Colors[0].X / plain.Colors[0].X, .81f) &&
            Near(Build(Style(dryness: 1), 0, 1).Colors[8].X / plain.Colors[8].X, 1.1f));
    }

    private static WorldHairRibbonMesh Build(WorldCastStyle style, int first, int count) =>
        WorldHairRibbons.Build(WorldHairRoots.Find(Crown, [0, 1, 2], style.HairPattern == "coily")!, style, 7, first, count, Phases);

    private static bool Sized(WorldHairRibbonMesh hair, int vertices, int indices) =>
        hair.Positions.Length == 8 * vertices && hair.Indices.Length == 8 * indices &&
        hair.Indices.Max() == 8 * vertices - 1 && hair.Positions.All(p => float.IsFinite(p.X + p.Y + p.Z));

    private static WorldCastStyle Style(string? pattern = null, float oil = 0, float dryness = 0) =>
        new() { Fiber = new(0, pattern, oil, dryness) };

    private static Vector3 Middle(WorldHairRibbonMesh hair, int vertex) => (hair.Positions[vertex] + hair.Positions[vertex + 1]) / 2;
    private static bool Near(float value, float expected) => MathF.Abs(value - expected) < 1e-4f;
}
