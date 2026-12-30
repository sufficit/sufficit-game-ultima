using System.Numerics;
using Ultima.Models.Core;
using Ultima.Terrain;

// The colour conversions are decided with no scene, page or graphics card.
internal static class WorldColourChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Black and white keep their ends in linear light",
            WorldColour.Linear(0) == Vector3.Zero && Near(WorldColour.Linear(0xFFFFFF), Vector3.One));
        check("Each channel of a packed colour is read in its place",
            Near(WorldColour.Linear(0xFF800A), new(1, .2158605f, .0030353f)));
        check("Bits above the colour are ignored", WorldColour.Linear(0x7F336699) == WorldColour.Linear(0x336699));
        check("A dark channel is encoded on the straight part of the curve", MathF.Abs(WorldColour.Encode(.001f) - .01292f) < 2e-6f);
        check("Encoding undoes the conversion to linear light",
            Enumerable.Range(0, 256).All(value => MathF.Abs(WorldColour.Encode(WorldColour.Linear(value).Z) - value / 255f) < 2e-5f));
        check("Black hair stays black and bright profile hair stops at white",
            Near(WorldColour.Hair(0, true), Vector3.Zero) && Near(WorldColour.Hair(0xFFFFFF, true), Vector3.One));
        check("The hair pigment lifts its midtones",
            Near(WorldColour.Hair(0x808080, false), new Vector3(.3705130f)));
        check("A profile colour is lifted more than an authored one",
            Near(WorldColour.Hair(0x808080, true), new Vector3(.4484244f)));
        check("A body colour is packed in its place, and channels out of range stop at the ends",
            WorldColour.Pack(new(.2, .4, .6)) == 0x336699 && WorldColour.Pack(new(2, -1, 1)) == 0xFF00FF);
        check("A written colour is read channel by channel, without conversion to linear light",
            Near(WorldColour.Read("#336699"), new(.2f, .4f, .6f)));
    }

    private static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 5e-6f;
}
