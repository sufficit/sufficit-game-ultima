using System.Text.Json;
using Ultima.Terrain;

// The world HUD's sample is decided and written with no scene, page or graphics card.
internal static class WorldHudSampleChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var light = new double[WorldLighting.FrameSize];
        light[WorldLighting.NaturalLight] = .75;
        light[WorldLighting.Sky + 1] = 1;
        var hud = new WorldHudSample();
        var range = WorldHud.MarkerRange;
        WorldHudSample.Marker[] markers =
        [
            new(range, 0, WorldHudSample.Player), new(range + 1, 0, WorldHudSample.Player), new(range + 1, 2, WorldHudSample.Character),
        ];
        JsonElement Sample(double x, double now, WorldHudSample.Room? room = null)
        {
            using var json = JsonDocument.Parse(hud.Write(surface, x, 0, .5, now, 60000, light, markers, room));
            return json.RootElement.Clone();
        }

        var open = Sample(0, 100);
        check("The HUD sample carries the player's place, turn, world clock and light",
            open.GetProperty("x").GetDouble() == 0 && open.GetProperty("yaw").GetDouble() == .5 &&
            open.GetProperty("epoch").GetDouble() == 60000 && open.GetProperty("light").GetDouble() == .75);
        var shown = open.GetProperty("markers");
        check("The radar shows players within the map range and the world's characters at any distance",
            shown.GetArrayLength() == 2 && shown[0][0].GetDouble() == range && shown[0][2].GetInt32() == WorldHudSample.Player &&
            shown[1][1].GetDouble() == 2 && shown[1][2].GetInt32() == WorldHudSample.Character);
        check("The first sample carries the radar's ground and the open world has no room",
            open.GetProperty("radar")[2].GetArrayLength() == WorldHud.RadarSamples * WorldHud.RadarSamples * 4 &&
            open.GetProperty("room").ValueKind == JsonValueKind.Null);
        check("The radar's ground is not sent again while the player stays in the same cell",
            Sample(1, 300).GetProperty("radar").ValueKind == JsonValueKind.Null);
        check("The radar's ground is sent again in another cell, centred there, and after its time",
            Sample(8, 400).GetProperty("radar")[0].GetDouble() == 8 &&
            Sample(8, 400 + WorldHud.RadarRefreshMs).GetProperty("radar").ValueKind == JsonValueKind.Array);

        var inside = Sample(40, 20000, new(-5, 5, -4, 4));
        var readings = inside.GetProperty("readings");
        check("A room sends its bounds and its own range, with no ground, sun or wind",
            inside.GetProperty("room").GetProperty("minX").GetDouble() == -5 && inside.GetProperty("room").GetProperty("maxZ").GetDouble() == 4 &&
            inside.GetProperty("radar").ValueKind == JsonValueKind.Null && readings.GetArrayLength() == WorldHud.ReadingsSize &&
            Math.Abs(readings[0].GetDouble() - 4.8) < 1e-12 && readings[1].ValueKind == JsonValueKind.Null &&
            readings[4].ValueKind == JsonValueKind.Null);
    }
}
