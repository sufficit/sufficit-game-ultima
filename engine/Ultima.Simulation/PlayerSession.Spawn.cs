using System.Text.Json;

namespace Ultima.Terrain;

// Where the player is put back: a saved pose, the start of a room or the start of the world.
internal sealed partial class PlayerSession
{
    /// <summary>
    /// Reads a saved pose, JSON {x, z, ry}. Null when a value is missing or, in a room, when the place is outside its
    /// limits or inside something solid.
    /// </summary>
    internal (double X, double Z, double Yaw)? ReadSpawn(string json, WorldGround ground, bool room)
    {
        using var document = JsonDocument.Parse(json);
        double x = SpawnValue(document.RootElement, "x"), z = SpawnValue(document.RootElement, "z"), yaw = SpawnValue(document.RootElement, "ry");
        if (!double.IsFinite(x + z + yaw)) return null;
        return room && !Movement.CanOccupyScenePosition(x, z, ground.Surface.Height(x, z)) ? null : (x, z, yaw);
    }

    /// <summary>Puts the body at a place, standing still, with the camera rules started over behind it.</summary>
    internal void PlaceBody(PlayerSimulation body, double x, double z, double yaw)
    {
        body.Place(x, z, yaw);
        ResetJump(body);
        Movement.Stop();
        Camera.Reset(yaw);
    }

    private static double SpawnValue(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
