namespace Ultima.Terrain;

/// <summary>
/// Placement of the dressed avatar's visual root and the garment morph weights for a frame. Output layout:
/// 0-2 authored pelvis travel (x, y, z), 3 whether the feet follow the ground (1/0), 4 whether a low posture places
/// the body (1/0), 5 body pitch, 6 body height, 7 body yaw, 8 lying weight, then seven morph influences for each
/// fabric slot (shirt, trousers, hood): back, compression, front, left, right, lift, drop.
/// </summary>
internal static class PlayerSkinPlacement
{
    internal const int Fabric = 9, FabricSlots = 3, FabricTargets = 7, OutputSize = Fabric + FabricSlots * FabricTargets;
    /// <summary>The authored clips were captured on a body of this height, in metres.</summary>
    internal const double SourceHeight = 1.8;
    /// <summary>Below this weight a low posture leaves the feet to the ground solver.</summary>
    internal const double FootThreshold = .025;
    /// <summary>A crawling body rests this high, and a sitting body this low, per unit of scale.</summary>
    internal const double CrawlLift = .16, SitDrop = .60;
    /// <summary>Share of the garment spring response kept where a pose presses fabric against a surface.</summary>
    internal const double PressedFreedom = .20;

    /// <summary>
    /// <paramref name="posture"/> is (elevation, crouch, prone, sit, tuck, crawl, fall yaw); <paramref name="authored"/>
    /// is (pose weight, pelvis weight, pelvis x, y, z); <paramref name="cloth"/> holds three garment channels
    /// (forward, side, rise) per slot starting at index 1, 4 and 7.
    /// </summary>
    internal static void Apply(ReadOnlySpan<double> posture, double support, double rootY, double floorOffset,
        double scaleY, double height, ReadOnlySpan<double> authored, ReadOnlySpan<double> cloth, Span<double> output)
    {
        double elevation = posture[0], prone = posture[2], sit = posture[3], tuck = posture[4], crawl = posture[5], fallYaw = posture[6];
        output[0] = output[1] = output[2] = 0;
        if (authored[0] > 0 && authored[1] > 0)
        {
            // Source pelvis travel in metres, scaled to the avatar's height.
            var scale = authored[1] * height / SourceHeight;
            (output[0], output[1], output[2]) = (authored[2] * scale, authored[3] * scale, authored[4] * scale);
        }
        output[3] = prone < FootThreshold && sit < FootThreshold && tuck < FootThreshold ? 1 : 0;

        var low = prone != 0 || sit != 0;
        output[4] = low ? 1 : 0;
        var lying = Math.Max(0, prone - crawl);
        output[5] = low ? (crawl - lying) * Math.PI / 2 : 0;
        var standingY = -floorOffset;
        var lowY = support + elevation - rootY + CrawlLift * scaleY;
        output[6] = low ? standingY + (lowY - standingY) * crawl - SitDrop * scaleY * sit : standingY;
        output[7] = low ? lying * fallYaw : 0;
        output[8] = low ? lying : 0;

        // Only free edges move; a pose that presses the fabric against a surface reduces the response.
        var contact = lying;
        var freedom = 1 - (1 - PressedFreedom) * Math.Max(contact, sit);
        for (var slot = 0; slot < FabricSlots; slot++)
        {
            var c = 1 + slot * 3;
            double fore = cloth[c], side = cloth[c + 1], rise = cloth[c + 2];
            var o = Fabric + slot * FabricTargets;
            output[o] = Math.Max(0, -fore) * freedom;
            output[o + 1] = contact;
            output[o + 2] = Math.Max(0, fore) * freedom;
            output[o + 3] = Math.Max(0, -side) * freedom;
            output[o + 4] = Math.Max(0, side) * freedom;
            output[o + 5] = Math.Max(0, rise) * freedom;
            output[o + 6] = Math.Max(0, -rise) * freedom;
        }
    }
}
