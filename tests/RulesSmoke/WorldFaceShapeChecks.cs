using System.Numerics;
using Ultima.Terrain;

// How a face takes its style is decided with no scene, page or graphics card.
internal static class WorldFaceShapeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var plain = default(WorldCastStyle);
        var full = plain with { Jaw = 1, Nose = 1, NoseWidth = 1, Lips = 1 };
        Vector3 jaw = new(.05f, 1.493f, .094f), nose = new(0, 1.54f, .13f), lips = new(0, 1.508f, .13f), nostril = new(.0095f, 1.541f, .13f);

        check("A face with no style keeps its points", WorldFaceShape.Move(jaw, plain) == jaw && WorldFaceShape.Move(nose, plain) == nose);
        check("The neck, the forehead and the back of the head stay fixed",
            Fixed(new(.05f, 1.44f, .10f)) && Fixed(new(.05f, 1.59f, .10f)) && Fixed(new(.05f, 1.493f, .02f)));
        check("A wide jaw moves sideways only", Near(WorldFaceShape.Move(jaw, plain with { Jaw = 1 }), new(.059f, 1.493f, .094f)));
        check("A narrow jaw moves inward", Near(WorldFaceShape.Move(jaw, plain with { Jaw = -1 }), new(.041f, 1.493f, .094f)));
        check("The nose comes forward", Near(WorldFaceShape.Move(nose, plain with { Nose = 1 }), new(0, 1.54f, .136f)));
        check("The lips come forward", Near(WorldFaceShape.Move(lips, plain with { Lips = 1 }), new(0, 1.508f, .134f)));
        check("The nostrils widen less away from their centre",
            Near(WorldFaceShape.Move(nostril, plain with { NoseWidth = 1 }), new(.010675625f, 1.541f, .13f)));

        Vector3 lash = new(.03f, 1.584f, .138f);
        var accents = plain with { Eyes = 1, Brows = 1, Lashes = 1 };
        check("The eyes move forward and the brows up",
            Near(WorldFaceShape.Accent("avatar-eyes", accents)!(lash), new(.03f, 1.584f, .1398f)) &&
            Near(WorldFaceShape.Accent("avatar-brows", accents)!(lash), new(.03f, 1.587f, .138f)));
        check("The lashes grow away from the lid", Near(WorldFaceShape.Accent("avatar-lashes", accents)!(lash), new(.03f, 1.5852f, .1395f)));
        check("Other materials and an unset style move nothing",
            WorldFaceShape.Accent("avatar-skin", accents) is null && WorldFaceShape.Accent(null, accents) is null &&
            WorldFaceShape.Accent("avatar-eyes", plain) is null);
        check("The ink of a drawn face is dark brown, rough and gives off a little light",
            WorldFaceShape.Ink == new Vector3(.10f, .045f, .028f) && WorldFaceShape.InkGlow == new Vector3(.035f, .014f, .009f) &&
            WorldFaceShape.InkRoughness == .9f);

        bool Fixed(Vector3 point) => WorldFaceShape.Move(point, full) == point;
    }

    private static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 2e-6f;
}
