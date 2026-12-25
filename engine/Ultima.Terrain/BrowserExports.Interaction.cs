using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>The yaw after facing a dialogue partner or an action point (NaN coordinates when absent).</summary>
    [JSExport]
    internal static double CharacterFacingYaw(double yaw, double x, double z, bool listening, double partnerX,
        double partnerZ, double actionX, double actionZ, double distance, double delta) =>
        PlayerFacing.Yaw(yaw, x, z, listening, partnerX, partnerZ, actionX, actionZ, distance, delta);

    private static readonly double[] SkinPlacementResult = new double[PlayerSkinPlacement.OutputSize];

    /// <summary>
    /// Dressed avatar placement and garment morph weights for a frame; see <see cref="PlayerSkinPlacement"/> for the
    /// inputs and the output layout.
    /// </summary>
    [JSExport]
    internal static double[] PlaceSkin(double[] posture, double support, double rootY, double floorOffset, double scaleY,
        double height, double[] authored, double[] cloth)
    {
        PlayerSkinPlacement.Apply(posture, support, rootY, floorOffset, scaleY, height, authored, cloth, SkinPlacementResult);
        // Airborne poses keep the skinned ankles following the continuous driver targets.
        if (_player.Posture.Airborne && posture[2] < PlayerSkinPlacement.FootThreshold && posture[3] < PlayerSkinPlacement.FootThreshold)
            SkinPlacementResult[3] = 1;
        if (DragActive)
        {
            // Brace over the planted feet before the leg and palm solvers run.
            SkinPlacementResult[1] -= height * .07;
            SkinPlacementResult[2] += height * .105;
        }
        return SkinPlacementResult;
    }

    private static readonly double[] PostureBlendResult = new double[PlayerPostureBlend.OutputSize];

    /// <summary>
    /// Final procedural rig angles after blending the posture frame (see <see cref="PlayerPostureBlend"/>) into the
    /// current upper-body, shoulder, elbow, hip and knee pitches.
    /// </summary>
    [JSExport]
    internal static double[] BlendPosture(double[] pose, double[] current)
    {
        PlayerPostureBlend.Apply(pose, current, PostureBlendResult);
        return PostureBlendResult;
    }

    /// <summary>Whether a character at (x, z) takes part in limb contacts with the player at (playerX, playerZ).</summary>
    [JSExport]
    internal static bool InContactRange(double playerX, double playerZ, double x, double z) =>
        PlayerCharacterSpace.InContactRange(playerX, playerZ, x, z);

    /// <summary>The item name a collected garden object gives, by catalog asset or model.</summary>
    [JSExport]
    internal static string ResourceLabel(string asset) => WorldResourceLabels.Label(asset);

    /// <summary>Whether (x, z) is within talking distance of (otherX, otherZ).</summary>
    [JSExport]
    internal static bool IsNear(double x, double z, double otherX, double otherZ) => WorldInteraction.Near(x, z, otherX, otherZ);

    /// <summary>Whether the action button plays the inspect action.</summary>
    [JSExport]
    internal static bool InteractionInspects(bool frozen, bool lantern, bool nearNpc, bool objectNearby) =>
        WorldInteraction.Inspects(frozen, lantern, nearNpc, objectNearby);

    /// <summary>The message that stops a collection click, or an empty string when it may proceed.</summary>
    [JSExport]
    internal static string CollectionRefusal(bool reachable, bool collected) =>
        WorldInteraction.CollectionRefusal(reachable, collected) ?? "";
}
