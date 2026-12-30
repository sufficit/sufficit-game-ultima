using System.Globalization;
using System.Text;

namespace Ultima.Terrain;

/// <summary>
/// The world HUD's sample (compass, radar, sun and wind readings) as JSON. It decides who appears on the radar and when
/// the radar's ground is due again; <see cref="WorldHud"/> gives ranges, bearings and colours. It uses no renderer type.
/// </summary>
internal sealed class WorldHudSample
{
    /// <summary>Marker kinds: a character of the world is always sent, another player only within the map range.</summary>
    internal const int Character = 0, Player = 1;

    internal readonly record struct Marker(double X, double Z, int Kind);

    /// <summary>The walkable bounds of a room, in metres.</summary>
    internal readonly record struct Room(double MinX, double MaxX, double MinZ, double MaxZ);

    private double _radarX = double.NaN, _radarZ = double.NaN, _nextRadar;

    /// <summary>
    /// Writes the sample around the player. <paramref name="now"/> is the frame clock and <paramref name="epoch"/> the
    /// world clock, both in milliseconds; <paramref name="light"/> is a <see cref="WorldLighting"/> frame. A room has no
    /// sun, wind or radar ground.
    /// </summary>
    internal string Write(TerrainSurface surface, double x, double z, double yaw, double now, double epoch,
        ReadOnlySpan<double> light, IReadOnlyList<Marker> markers, Room? room)
    {
        var readings = new double[WorldHud.ReadingsSize];
        if (room is { } inside)
        {
            var span = Math.Max(inside.MaxX - inside.MinX, inside.MaxZ - inside.MinZ);
            WorldHud.Readings(0, double.NaN, 0, double.NaN, 0, 0, span, readings);
        }
        else
        {
            var wind = WorldWind.At(x, z, epoch / 1000, light[WorldLighting.Wind]);
            const int sky = WorldLighting.Sky;
            var strength = Math.Sqrt(wind.East * wind.East + wind.North * wind.North) / WorldWind.MetresPerSecondPerStrength;
            WorldHud.Readings(light[sky], light[sky + 1], light[sky + 2], wind.East, wind.North, strength, double.NaN, readings);
        }

        var json = new StringBuilder("{\"x\":").Append(N(x)).Append(",\"z\":").Append(N(z))
            .Append(",\"yaw\":").Append(N(yaw)).Append(",\"epoch\":").Append(N(epoch)).Append(",\"markers\":[");
        var first = true;
        foreach (var marker in markers)
        {
            if (marker.Kind == Player && !(double.Hypot(marker.X - x, marker.Z - z) <= WorldHud.MarkerRange)) continue;
            json.Append(first ? "[" : ",[").Append(N(marker.X)).Append(',').Append(N(marker.Z)).Append(',').Append(marker.Kind).Append(']');
            first = false;
        }
        json.Append("],\"radar\":");
        if (room is not null || !WorldHud.RadarRefresh(x, z, _radarX, _radarZ, now, _nextRadar, out var centreX, out var centreZ)) json.Append("null");
        else
        {
            (_radarX, _radarZ, _nextRadar) = (centreX, centreZ, now + WorldHud.RadarRefreshMs);
            json.Append('[').Append(N(centreX)).Append(',').Append(N(centreZ)).Append(",[")
                .AppendJoin(',', WorldRadar.Tile(surface, centreX, centreZ)).Append("]]");
        }
        json.Append(",\"windRadar\":null,\"room\":");
        if (room is { } bounds)
        {
            json.Append("{\"minX\":").Append(N(bounds.MinX)).Append(",\"maxX\":").Append(N(bounds.MaxX))
                .Append(",\"minZ\":").Append(N(bounds.MinZ)).Append(",\"maxZ\":").Append(N(bounds.MaxZ)).Append('}');
        }
        else json.Append("null");
        json.Append(",\"readings\":[").AppendJoin(',', readings.Select(N)).Append(']');
        return json.Append(",\"light\":").Append(N(light[WorldLighting.NaturalLight])).Append('}').ToString();
    }

    // JSON has no NaN: an absent reading is null.
    private static string N(double value) => double.IsFinite(value) ? value.ToString("R", CultureInfo.InvariantCulture) : "null";
}
