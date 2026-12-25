using System.Numerics;
using System.Runtime.Versioning;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Keeps the dressed avatar's arms out of its torso during authored poses, as the Babylon.js game does
/// (character-arm-clearance.js): the engine (PlayerArmClearance) reads the torso and arm joints in actor space and,
/// when an arm would pass through the body, returns corrected upper arm and forearm rotations; the hand keeps the
/// orientation it had.
/// </summary>
[SupportedOSPlatform("browser")]
internal static class GraphicsPlayerArms
{
    private static readonly double[] Frame = new double[46];
    private static readonly double[] Corrected = new double[PlayerArmClearance.OutputLength];

    internal static void Clear(GraphicsCastSkin skin)
    {
        // Positions and rotations in the engine's actor space (Z mirrored, rotations in the clips' convention).
        void Point(string bone, int at)
        {
            if (skin.ActorTranslation(bone) is not { } point) return;
            (Frame[at], Frame[at + 1], Frame[at + 2]) = (point.X, point.Y, -point.Z);
        }
        Point("spine_01", 0);
        Point("spine_03", 3);
        var hands = new Quaternion?[2];
        for (var arm = 0; arm < 2; arm++)
        {
            var side = arm == 0 ? "_l" : "_r";
            var offset = 6 + arm * 20;
            string[] points = ["upperarm" + side, "lowerarm" + side, "hand" + side, "middle_01" + side];
            for (var i = 0; i < points.Length; i++) Point(points[i], offset + i * 3);
            for (var i = 0; i < 2; i++)
            {
                if (skin.ActorRotation(points[i]) is not { } rotation) return;
                var engine = GraphicsPlayerPoses.Convert(rotation);
                (Frame[offset + 12 + i * 4], Frame[offset + 13 + i * 4], Frame[offset + 14 + i * 4], Frame[offset + 15 + i * 4]) =
                    (engine.X, engine.Y, engine.Z, engine.W);
            }
            hands[arm] = skin.ActorRotation(points[2]);
        }
        var result = Corrected;
        PlayerArmClearance.Correct(Frame, result);
        if (result[0] == 0 && result[1] == 0 && result[2] == 0 && result[3] == 0) return;
        for (var arm = 0; arm < 2; arm++)
        {
            var side = arm == 0 ? "_l" : "_r";
            for (var i = 0; i < 2; i++)
            {
                var o = arm * 8 + i * 4;
                var corrected = GraphicsPlayerPoses.Convert(new((float)result[o], (float)result[o + 1], (float)result[o + 2], (float)result[o + 3]));
                skin.Turn((i == 0 ? "upperarm" : "lowerarm") + side, (_, _) => corrected);
            }
            if (hands[arm] is { } hand) skin.Turn("hand" + side, (_, _) => hand);
        }
    }
}
