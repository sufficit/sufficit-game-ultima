using System.Numerics;
using Ultima.Terrain;

// How fingers bend is decided with no scene, page or graphics card.
internal static class PlayerFingerCurlChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A hand that hangs straight down, with the index finger ahead (+Z) of the little finger.
        Vector3 wrist = new(0, 1, 0), index = new(0, .9f, .03f), middle = new(0, .9f, .01f), pinky = new(0, .9f, -.03f);
        var down = -Vector3.UnitY;
        var palm = PlayerFingerCurl.Palm(0, wrist, index, middle, pinky);
        check("Both palms face the body", Near(palm, Vector3.UnitX) &&
            Near(PlayerFingerCurl.Palm(1, wrist, index, middle, pinky), -Vector3.UnitX));
        check("A direction flattens into the palm", Near(PlayerFingerCurl.Planar(new(5, -2, 0), palm), down));

        var (axis, straight) = PlayerFingerCurl.Segment(1, 0, down, palm, down, Matrix4x4.Identity);
        var bent = Vector3.Transform(down, Quaternion.CreateFromAxisAngle(axis, .5f));
        check("A finger bends toward the palm", Near(bent, new(MathF.Sin(.5f), -MathF.Cos(.5f), 0)));
        check("The middle finger stays in line", Near(Vector3.Transform(down, straight), down));

        // A finger keeps a fifth of its angle to the middle finger, and closes by .28 radians at most.
        check("A spread finger closes toward the middle finger", Near(Closed(.1f, Matrix4x4.Identity), Spread(.02f)));
        check("A wide finger closes only so far", Near(Closed(.6f, Matrix4x4.Identity), Spread(.32f)));
        check("A mirrored bone closes the same way", Near(Closed(.1f, Matrix4x4.CreateScale(1, 1, -1)), Spread(.02f)));
        check("Only the first segment of a finger closes, and never the thumb",
            PlayerFingerCurl.Segment(0, 1, Spread(.1f), palm, down, Matrix4x4.Identity).Turn == Quaternion.Identity &&
            PlayerFingerCurl.Segment(4, 0, Spread(.1f), palm, down, Matrix4x4.Identity).Turn == Quaternion.Identity);
        check("The gait adds to the rest curl, and less to the thumb",
            MathF.Abs(PlayerFingerCurl.Bend(0, 1, .5) - .75f) < 1e-5f && MathF.Abs(PlayerFingerCurl.Bend(4, 0, .5) - .27f) < 1e-5f);

        // The index finger's direction in actor space after its turn at rest; this mirror is its own inverse.
        Vector3 Closed(float angle, Matrix4x4 bone)
        {
            var turn = PlayerFingerCurl.Segment(0, 0, Spread(angle), palm, down, bone).Turn;
            return Vector3.TransformNormal(Vector3.Transform(Vector3.TransformNormal(Spread(angle), bone), turn), bone);
        }
    }

    private static Vector3 Spread(float angle) => new(0, -MathF.Cos(angle), MathF.Sin(angle));

    private static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 1e-4f;
}
