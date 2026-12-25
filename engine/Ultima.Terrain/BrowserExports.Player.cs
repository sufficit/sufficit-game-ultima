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
    private static readonly double[] MovementResult = new double[5];
    private static readonly double[] InputResult = new double[7];

    private static HumanoidBody DefaultBody => PlayerSession.DefaultBody;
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
    {
        (forwardX, forwardZ) = PlayerForward(forwardX, forwardZ);
        (MovementResult[0], MovementResult[1], MovementResult[2], MovementResult[3]) = _player.Movement.Advance(
            x, _player.Posture.FeetAt(y), z, facing, forwardX, forwardZ, keyX, keyZ, analogX, analogZ, sprint, delta, _world.Ground.Surface, _world.Ground.Volumes, hasTunnels, aimYaw: _player.Camera.AimYaw);
        MovementResult[4] = _player.Movement.PivotProgress >= 0 ? 1 : 0;
        // [2] is the body yaw to apply this frame.
        MovementResult[2] = PlayerBodyYaw(facing, MovementResult[2], MovementResult[4] == 1, delta);
        return MovementResult;
    }

    [JSExport]
    internal static int NearbyObstacle(double x, double y, double z) => _player.Movement.NearbyObstacle(x, y, z);

    [JSExport]
    internal static bool CanStepOn(double minY, double maxY, double ground) => _player.Movement.CanStep(minY, maxY, ground);

    // 12 pose channels, 5 timeline channels, 7 leg channels and 13 support-probe channels, 2 hip rolls, 2 foot yaws, 2 lateral offsets, 2 knee swivels and 1 torso yaw.
    private const int GaitChannelsStart = 46;
    private static readonly double[] CharacterFrame = new double[GaitChannelsStart + PlayerGaitPose.ChannelCount];
    // 24 pose e pernas, seguidas de X, Z, orientação, fase da patrulha e distância.
    private static readonly double[] CompanionFrame = new double[29];
    private static readonly double[] LegResult = new double[9];

    [JSExport]
    internal static bool CanCollect(double dx, double dy, double dz) => PlayerPose.CanCollect(dx, dy, dz);

    [JSExport]
    internal static double[] AnimateCharacter(double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double elapsed, double duration,
        double distance, double delta, int nameLength, bool listening, bool frozen, double bend, double reach,
        bool hasLegs, bool isPlayer, bool hasTunnels)
    {
        AnimateCharacterFrame(CharacterFrame, x, y, z, yaw, phase, weight, clock, speech, elapsed, duration,
            distance, delta, nameLength, listening, frozen, bend, reach, hasLegs, isPlayer, hasTunnels,
            aimed: isPlayer && _player.Camera.View == PlayerCameraView.Close);
        return CharacterFrame;
    }

    [JSExport]
    internal static double[] AnimateCompanion(double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double delta, int nameLength,
        double homeX, double homeZ, double heading)
    {
        var motion = PlayerCompanionMotion.Patrol(x, z, yaw, homeX, homeZ, heading, delta);
        var allowed = _player.Characters.Move(PlayerCharacterSpace.Companion, x, y, z, motion.X, motion.Z);
        var travelled = double.Hypot(allowed.X - x, allowed.Z - z);
        AnimateCharacterFrame(CompanionFrame, allowed.X, y, allowed.Z, motion.Yaw, phase, weight, clock, speech,
            0, 0, travelled, delta, nameLength, false, false, 0, 0, true, false, false);
        _player.Characters.Set(PlayerCharacterSpace.Companion, allowed.X, CompanionFrame[17], allowed.Z);
        CompanionFrame[24] = allowed.X;
        CompanionFrame[25] = allowed.Z;
        CompanionFrame[26] = motion.Yaw;
        CompanionFrame[27] = allowed.Blocked ? heading : motion.Phase;
        CompanionFrame[28] = travelled;
        return CompanionFrame;
    }

    [JSExport]
    internal static void AddRemoteAvatar(int id, int nameLength, double x, double y, double z, double yaw)
        => _player.RemoteAvatars!.Add(id, nameLength, x, y, z, yaw);
    [JSExport]
    internal static void RemoveRemoteAvatar(int id) => _player.RemoteAvatars!.Remove(id);

    [JSExport]
    // limit is the outdoor world half size, NaN in an authored scene (see WorldRemoteSpawn.Target).
    internal static bool SetRemoteAvatarTarget(int id, double x, double z, double yaw, double limit)
    {
        if (!double.IsFinite(x) || !double.IsFinite(z) || !double.IsFinite(yaw)) return false;
        (x, z) = WorldRemoteSpawn.Target(x, z, limit);
        var (sceneX, sceneZ) = _player.Movement.ClampPosition(x, z);
        return _player.RemoteAvatars!.Target(id, sceneX, sceneZ, yaw);
    }

    [JSExport]
    internal static double[] UpdateRemoteAvatars(double delta, double playerX, double playerZ)
        => _world.Cast.Advance(_player.RemoteAvatars!, delta).Tick(delta, playerX, playerZ);

    private static void AnimateCharacterFrame(Span<double> result, double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double elapsed, double duration,
        double distance, double delta, int nameLength, bool listening, bool frozen, double bend, double reach,
        bool hasLegs, bool isPlayer, bool hasTunnels, bool aimed = false)
    {
        clock += delta;
        speech = Math.Max(0, speech - delta);
        var (next, previous, progress) = PlayerPose.AdvanceAction(elapsed, duration, delta, frozen);
        var naturalGait = isPlayer && _player.Movement.NaturalGait;
        var walkSpeed = isPlayer ? _player.Movement.WalkingSpeed : PlayerMovement.WalkSpeed;
        var runSpeed = isPlayer ? _player.Movement.RunningSpeed : PlayerMovement.RunSpeed;
        var strideLength = PlayerPose.StrideLength;
        var pivot = isPlayer ? _player.Movement.PivotProgress : -1;
        if (isPlayer)
        {
            if (naturalGait && pivot < 0 && !aimed && distance > 0 && _player.Feet.Resting) phase = _player.Feet.ResumePhase(phase);
            var strideDistance = _player.Feet.Begin(x, z, yaw, distance, aimed);
            if (pivot < 0) distance = strideDistance;
            if (naturalGait)
            {
                var pace = delta > 0 ? distance / delta : 0;
                var strideMultiplier = PlayerFootContacts.StrideMultiplierAt(pace, walkSpeed, runSpeed);
                _player.Feet.StrideMultiplier += (strideMultiplier - _player.Feet.StrideMultiplier) * (1 - Math.Exp(-12 * delta));
            }
            strideLength = aimed ? _player.Feet.AimedStride : _player.Feet.Stride;
        }
        PlayerPose.Animate(result, phase, weight, clock, distance, delta, nameLength, listening,
            speech > 0 && listening, progress, bend, reach, strideLength, isPlayer, walkSpeed, runSpeed);
        result[12] = clock;
        result[13] = speech;
        result[14] = next;
        result[15] = previous;
        result[16] = progress;
        if (!hasLegs) return;
        Span<double> feet = stackalloc double[10];
        var spacing = isPlayer ? _player.Body.LegSpacing : DefaultBody.LegSpacing;
        var shoeOffset = isPlayer ? _player.Body.ShoeOffset : DefaultBody.ShoeOffset;
        var speed = delta > 0 ? distance / delta : 0;
        PlayerPose.FootTargets(feet, yaw, result[0], result[1], speed, spacing, shoeOffset, strideLength,
            walkSpeed, runSpeed, softSwing: naturalGait, liftScale: Math.Clamp(_player.Body.LegLength / DefaultBody.LegLength, .75, 1.35));
        Span<double> contact = stackalloc double[4];
        if (isPlayer)
        {
            if (pivot >= 0)
            {
                _player.Feet.ApplyPivot(feet, contact, _player.Body.LegSpacing, _player.Body.ShoeOffset, _player.Movement.PivotStart, _player.Movement.PivotTurn, pivot,
                    delta > 0 ? distance / delta : 0);
                if (pivot >= 1) result[0] = _player.Feet.PivotExitPhase;
            }
            else if (_player.Feet.Apply(feet, contact, result[0], _player.Body.LegSpacing, _player.Body.ShoeOffset, delta, softSwing: naturalGait, PlayerPose.StanceShare(naturalGait, speed, walkSpeed, runSpeed)) && !naturalGait)
                _player.Movement.Trip(0.7);
            _player.Ledge.FollowFlight(feet, contact, _player.Feet, _player.Posture, _player.Body.LegLength, yaw, spacing, shoeOffset, delta);
            PlayerPose.Brace(result, _player.Movement.Recover(delta));
        }
        var leftX = x + feet[2];
        var leftZ = z + feet[3];
        var rightX = x + feet[6];
        var rightZ = z + feet[7];
        var useVolume = isPlayer && hasTunnels;
        var ground = Floor(x, z, y, useVolume);
        var leftFloor = Floor(leftX, leftZ, y, useVolume);
        var rightFloor = Floor(rightX, rightZ, y, useVolume);
        if (!isPlayer)
        {
            PlayerPose.SolveLegs(result[17..24], ground, y, delta, DefaultBody.FloorOffset,
                DefaultBody.HipHeight, DefaultBody.FemurLength, DefaultBody.AnkleHeight + HumanoidBody.SoleClearance,
                feet[0], feet[1], leftFloor, false, feet[4], feet[5], rightFloor, false, feet[8], feet[9]);
            return;
        }
        _player.Ledge.Update(_player.Movement, _player.Posture, feet, x, z, yaw + contact[2], yaw + contact[3], _player.Body.Height, ground, delta);
        var leftGroundSupport = leftFloor;
        var rightGroundSupport = rightFloor;
        if (naturalGait && !useVolume && _player.Posture.CanBalance)
        {
            leftGroundSupport = MatchFootToSlope(leftX, leftZ, yaw + contact[2], leftFloor, ref feet[8]);
            rightGroundSupport = MatchFootToSlope(rightX, rightZ, yaw + contact[3], rightFloor, ref feet[9]);
        }
        Span<double> legs = stackalloc double[9];
        var easing = _player.SwingEase.Limits(ground, delta, leftGroundSupport, rightGroundSupport, naturalGait);
        PlayerPose.SolveLegs(legs, ground, y, delta, _player.Body.FloorOffset, _player.Body.HipHeight, _player.Body.FemurLength, _player.AnkleOffset,
            feet[0], feet[1], leftGroundSupport, false, feet[4], feet[5], rightGroundSupport, false,
            feet[8], feet[9], contact[0], contact[1], _player.Body.TibiaLength,
            swingFloor: easing.Floor, ceiling: easing.Ceiling);
        _player.SwingEase.Remember(legs[0], ground);
        legs[..7].CopyTo(result[17..24]);
        result[24] = ground;
        result[25] = leftX;
        result[26] = leftZ;
        result[27] = leftFloor;
        result[28] = feet[0];
        result[29] = feet[1];
        result[30] = rightX;
        result[31] = rightZ;
        result[32] = rightFloor;
        result[33] = feet[4];
        result[34] = feet[5];
        result[35] = feet[8];
        result[36] = feet[9];
        result[37] = legs[7];
        result[38] = legs[8];
        result[39] = contact[2];
        result[40] = contact[3];
        result[41] = contact[0];
        result[42] = contact[1];
        result[43] = PlayerPose.KneeSwivel(contact[2]);
        result[44] = PlayerPose.KneeSwivel(contact[3]);
        result[45] = pivot is > 0 and < 1 ? -Math.Sign(_player.Movement.PivotTurn) * 0.23 * Math.Sin(Math.PI * pivot) : 0;
        var gaitWeight = result[1] * (1 - Math.Sin(Math.PI * Math.Clamp(progress, 0, 1)));
        var gait = result[GaitChannelsStart..];
        PlayerGaitPose.Write(gait, result[0], gaitWeight, speed, _player.Body.Height, walkSpeed, runSpeed);
        if (naturalGait)
        {
            PlayerGaitPose.ApplyAuthoredWalk(result, gait, gaitWeight, speed, _player.Body.Height, walkSpeed, runSpeed);
            var walking = 1 - PlayerPose.SmoothStep(walkSpeed, runSpeed, speed);
            gait[8] = _player.LeftArmSwing.AdvanceElbow(result[10], gait[8], walking, gaitWeight, delta);
            gait[9] = _player.RightArmSwing.AdvanceElbow(result[11], gait[9], walking, gaitWeight, delta);
        }
        _player.Ledge.CounterSwing(result, _player.Posture, delta);
        var leftForearm = result[2] + result[10] + gait[8];
        var rightForearm = result[2] + result[11] + gait[9];
        gait[10] = _player.LeftArmSwing.Advance(leftForearm, delta);
        gait[11] = _player.RightArmSwing.Advance(rightForearm, delta);
        _player.LeftArmSwing.AdvanceFingers(leftForearm, delta, gait[12..15], PlayerGaitPose.RunFist(naturalGait, gaitWeight, speed, walkSpeed, runSpeed));
        _player.RightArmSwing.AdvanceFingers(rightForearm, delta, gait[15..18], PlayerGaitPose.RunFist(naturalGait, gaitWeight, speed, walkSpeed, runSpeed));
        if (naturalGait && _player.Posture.CanBalance)
        {
            _player.LimbPendulums.Apply(_player.Body, result, gait, _player.Balance.Lean.Y, delta);
            AdvancePlayerBalance(result, gait, speed, delta);
        }
        if (naturalGait) PlayerGaitPose.DistributeSpineTwist(result, gait);
    }
    private static double Floor(double x, double z, double y, bool useVolume)
        => useVolume ? _world.Ground.Volumes.Floor(x, z, y, _player.Body.KneeHeight) : _world.Ground.Surface.Height(x, z);
}
