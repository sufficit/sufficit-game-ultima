using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>The yaw after facing a dialogue partner or an action point (NaN coordinates when absent).</summary>
    [JSExport]
    internal static double CharacterFacingYaw(double yaw, double x, double z, bool listening, double partnerX,
        double partnerZ, double actionX, double actionZ, double distance, double delta) =>
        PlayerFacing.Yaw(yaw, x, z, listening, partnerX, partnerZ, actionX, actionZ, distance, delta);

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
