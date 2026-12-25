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

    // Upper arm, lower arm, hand and middle finger of each side.
    private static readonly string[][] Bones =
        [["upperarm_l", "lowerarm_l", "hand_l", "middle_01_l"], ["upperarm_r", "lowerarm_r", "hand_r", "middle_01_r"]];
    private static readonly Quaternion?[] Hands = new Quaternion?[2];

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
        var hands = Hands;
        for (var arm = 0; arm < 2; arm++)
        {
            var offset = 6 + arm * 20;
            var points = Bones[arm];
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
            var points = Bones[arm];
            for (var i = 0; i < 2; i++)
            {
                var o = arm * 8 + i * 4;
                var corrected = GraphicsPlayerPoses.Convert(new((float)result[o], (float)result[o + 1], (float)result[o + 2], (float)result[o + 3]));
                skin.Turn(points[i], corrected);
            }
            if (hands[arm] is { } hand) skin.Turn(points[2], hand);
        }
    }
}
