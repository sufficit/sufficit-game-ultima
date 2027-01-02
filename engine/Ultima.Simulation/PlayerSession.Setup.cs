using System.Text.Json;
using Ultima.Models.Core;

namespace Ultima.Terrain;

// What a scene sets up before the first step: the body, the authored bounds and where the characters stand.
internal sealed partial class PlayerSession
{
    // Resolves the catalog values once. The physics state and the renderer packet share this body.
    internal PlayerBodyFrame ConfigureProfile(string profile, TerrainSurface surface)
    {
        var body = Humanoid.ResolveBody(JsonSerializer.Deserialize(profile, PlayerBodyJson.Default.HumanoidProfile));
        Configure(body, surface);
        EndCarry();
        Action.End();
        ResetPosture();
        Camera.SetDefaultRadius(PlayerCamera.DefaultRadius);
        CameraObstacles.Set([], 0);
        Input.Clear();
        return new(body, PlayerAnatomy.Create("humano", body.Height, body));
    }

    /// <summary>Puts the player in an authored room, with the camera at this distance.</summary>
    internal void EnterRoom(WorldSceneCast cast, WorldRoom room, double orbitRadius) =>
        ConfigureAuthoredScene(cast, room.Walk, room.Solids.Bounds, orbitRadius, room.Solids.Visible);

    // Walk bounds are empty, or [min x, max x, min z, max z] in metres.
    internal void ConfigureAuthoredScene(WorldSceneCast cast, double[] bounds, double[] boxes, double orbitRadius, int stepSurfaceCount)
    {
        Movement.SetSceneBounds(bounds);
        RemoteAvatars!.RecoverBlockedTargets = bounds.Length == 4;
        Movement.SetSolidBoxes(boxes, stepSurfaceCount);
        cast.SetScene(bounds, boxes);
        Camera.SetDefaultRadius(orbitRadius);
    }

    internal void SetCharacterPositions(
        double px, double py, double pz, double gx, double gy, double gz, double wx, double wy, double wz)
    {
        Characters.Set(PlayerCharacterSpace.Player, px, py, pz);
        Characters.Set(PlayerCharacterSpace.Guide, gx, gy, gz);
        Characters.Set(PlayerCharacterSpace.Companion, wx, wy, wz);
    }
}
