using System.Numerics;
using Ultima.Terrain;

// Authored hair takes its haircut with no scene, page or graphics card.
internal static class WorldHairShapeChecks
{
    private static readonly Vector3 Scalp = new(0, 1.62f, .06f);
    private static readonly Vector3 Side = new(.09f, 1.54f, .05f);
    private static readonly Vector3 Back = new(0, 1.60f, -.05f);

    internal static void Run(Action<string, bool> check)
    {
        check("hair is held at the scalp and free at the tips",
            WorldHairShape.TipWeight(Scalp) == 0 && Near(WorldHairShape.TipWeight(Side), 1) && Near(WorldHairShape.TipWeight(Back), 1));
        check("a plain style leaves the side locks as authored", Near(WorldHairShape.Move(Side, Style()), Side));
        check("a bob lengthens and widens the side locks",
            Near(WorldHairShape.Move(Side, Style("bob")), new(.11f, 1.461f, .042f)) &&
            Near(WorldHairShape.Move(Side with { X = -.09f }, Style("bob")), new(-.11f, 1.461f, .042f)));
        check("a coily bob hangs less than a straight one",
            WorldHairShape.Move(Side, Style("bob", "coily")).Y > WorldHairShape.Move(Side, Style("bob")).Y + .02f);
        check("each pattern gives the tips its own volume",
            Near(WorldHairShape.Move(Side, Style(pattern: "wavy")), new(.09442f, 1.5371f, .04675f)) &&
            Near(WorldHairShape.Move(Side, Style(pattern: "curly")), new(.10254f, 1.53178f, .04164f)) &&
            Near(WorldHairShape.Move(Side, Style(pattern: "coily")), new(.11334f, 1.5247f, .04729f)));
        check("a pattern does not move the hair at the scalp",
            WorldHairShape.Move(Scalp, Style(pattern: "coily")) == WorldHairShape.Move(Scalp, Style()));
        check("oil flattens the tips and dryness splays them",
            Near(WorldHairShape.Move(Back, Style(oil: 1)).Z, -.047f) && Near(WorldHairShape.Move(Back, Style(dryness: 1)).Z, -.05281f));
        check("oil darkens the roots and dryness pales the tips",
            Near(WorldHairShape.Tone(Scalp, Style(oil: 1)), .8f) && Near(WorldHairShape.Tone(Side, Style(oil: 1)), 1) &&
            Near(WorldHairShape.Tone(Scalp, Style(dryness: 1)), 1) && Near(WorldHairShape.Tone(Side, Style(dryness: 1)), 1.09f));
    }

    private static WorldCastStyle Style(string? haircut = null, string? pattern = null, float oil = 0, float dryness = 0) =>
        new() { Haircut = haircut, Fiber = new(0, pattern, oil, dryness) };

    private static bool Near(float value, float expected) => MathF.Abs(value - expected) < 1e-4f;
    private static bool Near(Vector3 value, Vector3 expected) => Vector3.Distance(value, expected) < 1e-4f;
}
