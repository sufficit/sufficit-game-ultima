using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using Ultima.Models.Core;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly PlayerSession _player = new();

    // The one player this process runs, handed to the scene that draws it.
    internal static PlayerSession Player => _player;
    private static readonly double[] SpawnResult = new double[2];
    private static readonly double[] InputResult = new double[7];

    private static readonly double[] CameraResult = new double[12];

    [JSExport]
    internal static string GetAnatomy(string kind, double height)
        => JsonSerializer.Serialize(PlayerAnatomy.Create(kind, height), AnatomyJsonContext.Default.AnatomyJointArray);

    [JSExport]
    internal static string ConfigurePlayer(string profile)
    {
        // Resolve the catalog values once per scene. The physics state and renderer packet share this body.
        var body = Humanoid.ResolveBody(JsonSerializer.Deserialize(profile, PlayerBodyJson.Default.HumanoidProfile));
        _player.Configure(body, _world.Ground.Surface);
        EndCarry();
        ResetPlayerPosture();
        _player.Camera.SetDefaultRadius(PlayerCamera.DefaultRadius);
        _player.CameraObstacles.Set([], 0);
        _player.Input.Clear();
        return JsonSerializer.Serialize(new PlayerBodyFrame(body, PlayerAnatomy.Create("humano", body.Height, body)),
            PlayerBodyJson.Default.PlayerBodyFrame);
    }

    [JSExport]
    internal static void ResetFootContacts() => _player.ResetFootContacts();

    [JSExport]
    internal static double[] PlacePlayer(double x, double y, double z)
    {
        (x, z) = _player.Movement.ClampPosition(x, z);
        (SpawnResult[0], SpawnResult[1]) = _player.Characters.Place(PlayerCharacterSpace.Player, x, y, z);
        _player.Characters.Set(PlayerCharacterSpace.Player, SpawnResult[0], y, SpawnResult[1]);
        _player.Camera.ResetFollow();
        return SpawnResult;
    }

    [JSExport]
    internal static void SetCharacterPositions(
        double px, double py, double pz, double gx, double gy, double gz, double wx, double wy, double wz)
    {
        _player.Characters.Set(PlayerCharacterSpace.Player, px, py, pz);
        _player.Characters.Set(PlayerCharacterSpace.Guide, gx, gy, gz);
        _player.Characters.Set(PlayerCharacterSpace.Companion, wx, wy, wz);
    }

    [JSExport]
    internal static int[] SetCharacterHitboxes(double[] values, int length)
    {
        _player.Characters.SetHitboxes(values.AsSpan(0, length), tagged: true);
        return length == 0 ? [] : _player.Characters.CollectLimbContacts();
    }

    [JSExport]
    internal static bool TryCharacterLimbPose(int id, int limb, double[] values, int length)
        => _player.Characters.TryLimbPose(id, limb, values.AsSpan(0, length));

    [JSExport]
    internal static double[] ResolveCharacterContacts()
    {
        var corrections = _player.Characters.ResolveAnimatedContacts();
        for (var i = 0; i < corrections.Length; i += 3)
        {
            var id = (int)corrections[i];
            if (id >= 0) _player.RemoteAvatars!.CorrectPosition(id, corrections[i + 1], corrections[i + 2]);
            else if (id == PlayerCharacterSpace.Player) _player.Feet.Reset();
        }
        return corrections;
    }

    private static readonly double[] ShortFoot = new double[4];

    [JSExport]
    internal static double[] SolveShortenedFoot(double bodyY, double support, double forward, double lateral,
        double lift, double pitch)
    {
        PlayerPose.SolveSingleLeg(ShortFoot, bodyY + _player.Body.HipHeight - support - _player.AnkleOffset - lift,
            forward, lateral, _player.Body.FemurLength, pitch, _player.Body.TibiaLength);
        return ShortFoot;
    }

    [JSExport]
    internal static void OnFootContact(double shortening) => _player.Movement.TripOnFootContact(shortening);

    [JSExport]
    internal static void SetCameraObstacles(double[] bounds, double clearance)
        => _player.CameraObstacles.Set(bounds, clearance);

    [JSExport]
    internal static int[] QueryCameraObstacles(double minX, double minZ, double maxX, double maxZ)
        => _player.CameraObstacles.Query(minX, minZ, maxX, maxZ);

    [JSExport]
    internal static int CycleCameraView(double facing) => (int)_player.Camera.Cycle(facing);

    [JSExport]
    internal static void ResetCamera(double facing) => _player.Camera.Reset(facing);

    [JSExport]
    internal static double[] AdvanceCamera(double alpha, double beta, double radius, double maxZoom,
        double delta, bool frozen, double lookX, double lookY, double dragX, double dragY, double wheel, double floor)
    {
        _player.Camera.Advance(CameraResult, alpha, beta, radius, maxZoom, delta, frozen, lookX, lookY, dragX, dragY, wheel, floor);
        CameraResult[11] = _player.Body.CameraTargetHeight;
        return CameraResult;
    }

    [JSExport]
    internal static void StopPlayer() => _player.Movement.Stop();

    [JSExport]
    internal static void ConfigureAuthoredScene(double[] bounds, double[] boxes, double orbitRadius, int stepSurfaceCount)
    {
        _player.Movement.SetSceneBounds(bounds);
        _player.RemoteAvatars!.RecoverBlockedTargets = bounds.Length == 4;
        _player.Movement.SetSolidBoxes(boxes, stepSurfaceCount); _world.Cast.SetScene(bounds, boxes);
        _player.Camera.SetDefaultRadius(orbitRadius);
    }

    [JSExport]
    internal static bool CanOccupyAuthoredSpawn(double x, double z)
        => _player.Movement.CanOccupyScenePosition(x, z, _world.Ground.Surface.Height(x, z));

    [JSExport]
    internal static void SetPlayerPosition(double x, double y, double z)
        => _player.Characters.Set(PlayerCharacterSpace.Player, x, y, z);

    [JSExport]
    internal static void SetColliders(double[] colliders) => _player.Movement.SetColliders(colliders);

    [JSExport]
    internal static bool SetPlayerInputKey(string code, bool down) => ApplyPlayerInputKey(code, down);

    [JSExport]
    internal static bool SetPlayerInputTouch(bool look, double x, double y) => _player.Input.SetTouch(look, x, y);

    [JSExport]
    internal static int SetPlayerInputPad(double x, double y, double lookX, double lookY, double dpadX, double dpadY)
        => _player.Input.SetGamepad(x, y, lookX, lookY, dpadX, dpadY);

    [JSExport]
    internal static double[] ReadPlayerInput()
    {
        _player.Input.Read(InputResult);
        return InputResult;
    }

    [JSExport]
    internal static double[] MovePlayer(double x, double y, double z, double facing, double forwardX, double forwardZ,
        double keyX, double keyZ, double analogX, double analogZ, bool sprint, double delta, bool hasTunnels)
        => _player.Walk(_world.Ground, x, y, z, facing, forwardX, forwardZ, keyX, keyZ, analogX, analogZ, sprint, delta, hasTunnels);

    [JSExport]
    internal static int NearbyObstacle(double x, double y, double z) => _player.Movement.NearbyObstacle(x, y, z);

    [JSExport]
    internal static bool CanStepOn(double minY, double maxY, double ground) => _player.Movement.CanStep(minY, maxY, ground);

    [JSExport]
    internal static bool CanCollect(double dx, double dy, double dz) => PlayerPose.CanCollect(dx, dy, dz);

    [JSExport]
    internal static double[] AnimateCharacter(double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double elapsed, double duration,
        double distance, double delta, int nameLength, bool listening, bool frozen, double bend, double reach,
        bool hasLegs, bool isPlayer, bool hasTunnels)
        => _player.AnimateCharacter(_world.Ground, x, y, z, yaw, phase, weight, clock, speech, elapsed, duration,
            distance, delta, nameLength, listening, frozen, bend, reach, hasLegs, isPlayer, hasTunnels);

    [JSExport]
    internal static double[] AnimateCompanion(double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double delta, int nameLength,
        double homeX, double homeZ, double heading)
        => _player.AnimateCompanion(_world.Ground, x, y, z, yaw, phase, weight, clock, speech, delta, nameLength, homeX, homeZ, heading);

    [JSExport]
    internal static void AddRemoteAvatar(int id, int nameLength, double x, double y, double z, double yaw)
        => _player.RemoteAvatars!.Add(id, nameLength, x, y, z, yaw);
    [JSExport]
    internal static void RemoveRemoteAvatar(int id) => _player.RemoteAvatars!.Remove(id);

    [JSExport]
    // limit is the outdoor world half size, NaN in an authored scene (see WorldRemoteSpawn.Target).
    internal static bool SetRemoteAvatarTarget(int id, double x, double z, double yaw, double limit)
        => _player.TargetRemote(id, x, z, yaw, limit);

    [JSExport]
    internal static double[] UpdateRemoteAvatars(double delta, double playerX, double playerZ)
        => _world.Cast.Advance(_player.RemoteAvatars!, delta).Tick(delta, playerX, playerZ);
}
