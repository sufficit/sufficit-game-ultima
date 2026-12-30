using System.Globalization;
using System.Text;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The world HUD's sample (compass, radar, sun and wind readings), assembled here as the Babylon.js game's tick
    // assembles it: the engine (WorldHud) decides ranges, bearings and colour bands, and the page only draws.
    private double _radarX = double.NaN, _radarZ = double.NaN, _nextRadar;

    /// <summary>The HUD sample as JSON for the page's drawing (js/world-hud.js), at the engine's tick rate.</summary>
    internal string HudSample()
    {
        static string N(double value) => double.IsFinite(value) ? value.ToString("R", CultureInfo.InvariantCulture) : "null";
        var epoch = double.IsFinite(_epochAnchor) ? WorldEpochMs + _now - _epochAnchor : WorldEpochMs;
        if (_interior is { Walk: null }) return "";
        var room = _interior?.Walk;
        var readings = new double[WorldHud.ReadingsSize];
        if (room is null)
        {
            var wind = WorldWind.At(_sim.X, _sim.Z, epoch / 1000, _light[WorldLighting.Wind]);
            const int sky = WorldLighting.Sky;
            var strength = Math.Sqrt(wind.East * wind.East + wind.North * wind.North) / WorldWind.MetresPerSecondPerStrength;
            WorldHud.Readings(_light[sky], _light[sky + 1], _light[sky + 2],
                wind.East, wind.North, strength, double.NaN, readings);
        }
        else
        {
            var span = Math.Max(room.MaxX - room.MinX, room.MaxZ - room.MinZ);
            WorldHud.Readings(0, double.NaN, 0, double.NaN, 0, 0, span, readings);
        }
        var json = new StringBuilder("{");
        json.Append("\"x\":").Append(N(_sim.X)).Append(",\"z\":").Append(N(_sim.Z)).Append(",\"yaw\":").Append(N(_sim.Yaw)).Append(",\"epoch\":").Append(N(epoch));
        // Remote players within the engine's marker range (kind 1) and the two garden characters (kind 0).
        json.Append(",\"markers\":[");
        var first = true;
        void Marker(double x, double z, int kind)
        {
            json.Append(first ? "" : ",").Append('[').Append(N(x)).Append(',').Append(N(z)).Append(',').Append(kind).Append(']');
            first = false;
        }
        foreach (var (_, node) in _remotes.Values)
        {
            double x = node.Translation.X, z = -node.Translation.Z;
            if (double.Hypot(x - _sim.X, z - _sim.Z) <= WorldHud.MarkerRange) Marker(x, z, 1);
        }
        if (_guardian is not null) Marker(GuideX, GuideZ, 0);
        if (_wanderer is not null) Marker(_companion.X, _companion.Z, 0);
        json.Append("],\"radar\":");
        if (room is not null ||
            !WorldHud.RadarRefresh(_sim.X, _sim.Z, _radarX, _radarZ, _now, _nextRadar, out var centreX, out var centreZ)) json.Append("null");
        else
        {
            (_radarX, _radarZ, _nextRadar) = (centreX, centreZ, _now + WorldHud.RadarRefreshMs);
            json.Append('[').Append(N(_radarX)).Append(',').Append(N(_radarZ)).Append(",[").AppendJoin(',', WorldRadar.Tile(_world.Ground.Surface, _radarX, _radarZ)).Append("]]");
        }
        json.Append(",\"windRadar\":null,\"room\":");
        if (room is null) json.Append("null");
        else
        {
            json.Append("{\"minX\":").Append(N(room.MinX)).Append(",\"maxX\":").Append(N(room.MaxX))
                .Append(",\"minZ\":").Append(N(room.MinZ)).Append(",\"maxZ\":").Append(N(room.MaxZ)).Append('}');
        }
        json.Append(",\"readings\":[").AppendJoin(',', readings.Select(N)).Append(']');
        return json.Append(",\"light\":").Append(N(_light[WorldLighting.NaturalLight])).Append('}').ToString();
    }
}
