namespace Ultima.Terrain;

/// <summary>
/// Which placed assets block the player and how a blocking object becomes collision circles. The renderer measures
/// each mesh (bounds, position, scale, yaw) and registers the circles this returns.
/// </summary>
internal static class WorldObstacleRules
{
    /// <summary>Objects flatter than this, in metres, never block.</summary>
    internal const double MinimumHeight = .065;
    /// <summary>Circles smaller than this, in metres, are not tracked.</summary>
    internal const double MinimumRadius = .05;
    /// <summary>Longest row of circles that follows an elongated object.</summary>
    internal const int MaximumCircles = 7;
    /// <summary>Pine trunks block as a cylinder of this radius per unit of scale, not as the whole crown.</summary>
    internal const double PineTrunk = .28;
    /// <summary>Label of a planted object that is not in the solid table.</summary>
    internal const string PlantedLabel = "Objeto plantado";

    private static readonly Dictionary<string, string> Solid = new(StringComparer.Ordinal)
    {
        ["flora.pine"] = "Pinheiro", ["rock.boulder2"] = "Pedra", ["prop.log"] = "Tronco caído",
        ["prop.stump"] = "Toco", ["prop.lantern"] = "Luminária",
    };

    // Low vegetation the player walks through even when someone planted it.
    private static readonly HashSet<string> Soft = new(StringComparer.Ordinal)
        { "scenery.bush", "flora.flowers", "flora.mushroom", "flora.fern", "scenery.grass2" };

    internal static bool IsSolid(string asset) => Solid.ContainsKey(asset);

    /// <summary>Label of a blocking asset, or null when it does not block.</summary>
    internal static string? Label(string asset, bool planted) =>
        Solid.TryGetValue(asset, out var label) ? label : planted && !Soft.Contains(asset) ? PlantedLabel : null;

    /// <summary>Trunk radius per unit of scale for assets that block only at their trunk, or 0.</summary>
    internal static double TrunkScale(string asset) => asset == "flora.pine" ? PineTrunk : 0;

    /// <summary>
    /// Collision circles (x, z, radius) for an object at (x, z) with horizontal half extents, yaw and vertical span.
    /// A fixed radius makes one circle; an elongated object gets a row of circles along its long side. Returns no
    /// circles for objects that are too flat or too thin to block.
    /// </summary>
    internal static double[] Circles(double x, double z, double yaw, double halfX, double halfZ, double minY,
        double maxY, double fixedRadius)
    {
        if (maxY - minY < MinimumHeight) return [];
        var radius = fixedRadius > 0 ? fixedRadius : Math.Min(halfX, halfZ);
        if (radius < MinimumRadius) return [];
        var longSide = fixedRadius > 0 ? radius : Math.Max(halfX, halfZ);
        var span = Math.Max(0, longSide - radius);
        var parts = Math.Clamp(1 + (int)Math.Ceiling(span / radius), 1, MaximumCircles);
        var axis = yaw + (halfZ > halfX ? -Math.PI / 2 : 0);
        var (sin, cos) = Math.SinCos(axis);
        var circles = new double[parts * 3];
        for (var i = 0; i < parts; i++)
        {
            var offset = parts == 1 ? 0 : -span + 2 * span * i / (parts - 1);
            circles[i * 3] = x + cos * offset;
            circles[i * 3 + 1] = z - sin * offset;
            circles[i * 3 + 2] = radius;
        }
        return circles;
    }
}
