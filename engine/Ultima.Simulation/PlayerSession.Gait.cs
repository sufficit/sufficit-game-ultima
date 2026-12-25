using Ultima.Models.Core;

namespace Ultima.Terrain;

// The character frame of one player and of the characters around it: gait, feet on the ground, legs and arm swing.
// Each returned array belongs to this session and is written again by the next call.
internal sealed partial class PlayerSession
{
    // 12 pose channels, 5 timeline channels, 7 leg channels and 13 support-probe channels, 2 hip rolls, 2 foot yaws, 2 lateral offsets, 2 knee swivels and 1 torso yaw.
    private const int GaitChannelsStart = 46;
    private readonly double[] _characterFrame = new double[GaitChannelsStart + PlayerGaitPose.ChannelCount];
    // 24 pose and leg channels, then x, z, yaw, patrol heading and distance walked.
    private readonly double[] _companionFrame = new double[29];

    internal double[] AnimateCharacter(WorldGround world, double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double elapsed, double duration,
        double distance, double delta, int nameLength, bool listening, bool frozen, double bend, double reach,
        bool hasLegs, bool isPlayer, bool hasTunnels)
    {
        AnimateFrame(_characterFrame, world, x, y, z, yaw, phase, weight, clock, speech, elapsed, duration,
            distance, delta, nameLength, listening, frozen, bend, reach, hasLegs, isPlayer, hasTunnels,
            aimed: isPlayer && Camera.View == PlayerCameraView.Close);
        return _characterFrame;
    }

    internal double[] AnimateCompanion(WorldGround world, double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double delta, int nameLength,
        double homeX, double homeZ, double heading)
    {
        var motion = PlayerCompanionMotion.Patrol(x, z, yaw, homeX, homeZ, heading, delta);
        var allowed = Characters.Move(PlayerCharacterSpace.Companion, x, y, z, motion.X, motion.Z);
        var travelled = double.Hypot(allowed.X - x, allowed.Z - z);
        AnimateFrame(_companionFrame, world, allowed.X, y, allowed.Z, motion.Yaw, phase, weight, clock, speech,
            0, 0, travelled, delta, nameLength, false, false, 0, 0, true, false, false);
        Characters.Set(PlayerCharacterSpace.Companion, allowed.X, _companionFrame[17], allowed.Z);
        _companionFrame[24] = allowed.X;
        _companionFrame[25] = allowed.Z;
        _companionFrame[26] = motion.Yaw;
        _companionFrame[27] = allowed.Blocked ? heading : motion.Phase;
        _companionFrame[28] = travelled;
        return _companionFrame;
    }

    private void AnimateFrame(Span<double> result, WorldGround world, double x, double y, double z, double yaw,
        double phase, double weight, double clock, double speech, double elapsed, double duration,
        double distance, double delta, int nameLength, bool listening, bool frozen, double bend, double reach,
        bool hasLegs, bool isPlayer, bool hasTunnels, bool aimed = false)
    {
        clock += delta;
        speech = Math.Max(0, speech - delta);
        var (next, previous, progress) = PlayerPose.AdvanceAction(elapsed, duration, delta, frozen);
        var naturalGait = isPlayer && Movement.NaturalGait;
        var walkSpeed = isPlayer ? Movement.WalkingSpeed : PlayerMovement.WalkSpeed;
        var runSpeed = isPlayer ? Movement.RunningSpeed : PlayerMovement.RunSpeed;
        var strideLength = PlayerPose.StrideLength;
        var pivot = isPlayer ? Movement.PivotProgress : -1;
        if (isPlayer)
        {
            if (naturalGait && pivot < 0 && !aimed && distance > 0 && Feet.Resting) phase = Feet.ResumePhase(phase);
            var strideDistance = Feet.Begin(x, z, yaw, distance, aimed);
            if (pivot < 0) distance = strideDistance;
            if (naturalGait)
            {
                var pace = delta > 0 ? distance / delta : 0;
                var strideMultiplier = PlayerFootContacts.StrideMultiplierAt(pace, walkSpeed, runSpeed);
                Feet.StrideMultiplier += (strideMultiplier - Feet.StrideMultiplier) * (1 - Math.Exp(-12 * delta));
            }
            strideLength = aimed ? Feet.AimedStride : Feet.Stride;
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
        var spacing = isPlayer ? Body.LegSpacing : DefaultBody.LegSpacing;
        var shoeOffset = isPlayer ? Body.ShoeOffset : DefaultBody.ShoeOffset;
        var speed = delta > 0 ? distance / delta : 0;
        PlayerPose.FootTargets(feet, yaw, result[0], result[1], speed, spacing, shoeOffset, strideLength,
            walkSpeed, runSpeed, softSwing: naturalGait, liftScale: Math.Clamp(Body.LegLength / DefaultBody.LegLength, .75, 1.35));
        Span<double> contact = stackalloc double[4];
        if (isPlayer)
        {
            if (pivot >= 0)
            {
                Feet.ApplyPivot(feet, contact, Body.LegSpacing, Body.ShoeOffset, Movement.PivotStart, Movement.PivotTurn, pivot,
                    delta > 0 ? distance / delta : 0);
                if (pivot >= 1) result[0] = Feet.PivotExitPhase;
            }
            else if (Feet.Apply(feet, contact, result[0], Body.LegSpacing, Body.ShoeOffset, delta, softSwing: naturalGait, PlayerPose.StanceShare(naturalGait, speed, walkSpeed, runSpeed)) && !naturalGait)
                Movement.Trip(0.7);
            Ledge.FollowFlight(feet, contact, Feet, Posture, Body.LegLength, yaw, spacing, shoeOffset, delta);
            PlayerPose.Brace(result, Movement.Recover(delta));
        }
        var leftX = x + feet[2];
        var leftZ = z + feet[3];
        var rightX = x + feet[6];
        var rightZ = z + feet[7];
        var useVolume = isPlayer && hasTunnels;
        var ground = Floor(world, x, z, y, useVolume);
        var leftFloor = Floor(world, leftX, leftZ, y, useVolume);
        var rightFloor = Floor(world, rightX, rightZ, y, useVolume);
        if (!isPlayer)
        {
            PlayerPose.SolveLegs(result[17..24], ground, y, delta, DefaultBody.FloorOffset,
                DefaultBody.HipHeight, DefaultBody.FemurLength, DefaultBody.AnkleHeight + HumanoidBody.SoleClearance,
                feet[0], feet[1], leftFloor, false, feet[4], feet[5], rightFloor, false, feet[8], feet[9]);
            return;
        }
        Ledge.Update(Movement, Posture, feet, x, z, yaw + contact[2], yaw + contact[3], Body.Height, ground, delta);
        var leftGroundSupport = leftFloor;
        var rightGroundSupport = rightFloor;
        if (naturalGait && !useVolume && Posture.CanBalance)
        {
            leftGroundSupport = MatchFootToSlope(world.Surface, leftX, leftZ, yaw + contact[2], leftFloor, ref feet[8]);
            rightGroundSupport = MatchFootToSlope(world.Surface, rightX, rightZ, yaw + contact[3], rightFloor, ref feet[9]);
        }
        Span<double> legs = stackalloc double[9];
        var easing = SwingEase.Limits(ground, delta, leftGroundSupport, rightGroundSupport, naturalGait);
        PlayerPose.SolveLegs(legs, ground, y, delta, Body.FloorOffset, Body.HipHeight, Body.FemurLength, AnkleOffset,
            feet[0], feet[1], leftGroundSupport, false, feet[4], feet[5], rightGroundSupport, false,
            feet[8], feet[9], contact[0], contact[1], Body.TibiaLength,
            swingFloor: easing.Floor, ceiling: easing.Ceiling);
        SwingEase.Remember(legs[0], ground);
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
        result[45] = pivot is > 0 and < 1 ? -Math.Sign(Movement.PivotTurn) * 0.23 * Math.Sin(Math.PI * pivot) : 0;
        var gaitWeight = result[1] * (1 - Math.Sin(Math.PI * Math.Clamp(progress, 0, 1)));
        var gait = result[GaitChannelsStart..];
        PlayerGaitPose.Write(gait, result[0], gaitWeight, speed, Body.Height, walkSpeed, runSpeed);
        if (naturalGait)
        {
            PlayerGaitPose.ApplyAuthoredWalk(result, gait, gaitWeight, speed, Body.Height, walkSpeed, runSpeed);
            var walking = 1 - PlayerPose.SmoothStep(walkSpeed, runSpeed, speed);
            gait[8] = LeftArmSwing.AdvanceElbow(result[10], gait[8], walking, gaitWeight, delta);
            gait[9] = RightArmSwing.AdvanceElbow(result[11], gait[9], walking, gaitWeight, delta);
        }
        Ledge.CounterSwing(result, Posture, delta);
        var leftForearm = result[2] + result[10] + gait[8];
        var rightForearm = result[2] + result[11] + gait[9];
        gait[10] = LeftArmSwing.Advance(leftForearm, delta);
        gait[11] = RightArmSwing.Advance(rightForearm, delta);
        LeftArmSwing.AdvanceFingers(leftForearm, delta, gait[12..15], PlayerGaitPose.RunFist(naturalGait, gaitWeight, speed, walkSpeed, runSpeed));
        RightArmSwing.AdvanceFingers(rightForearm, delta, gait[15..18], PlayerGaitPose.RunFist(naturalGait, gaitWeight, speed, walkSpeed, runSpeed));
        if (naturalGait && Posture.CanBalance)
        {
            LimbPendulums.Apply(Body, result, gait, Balance.Lean.Y, delta);
            AdvanceBalance(result, gait, speed, delta);
        }
        if (naturalGait) PlayerGaitPose.DistributeSpineTwist(result, gait);
    }

    /// <summary>Floor under a point: the tunnel floor within the knee's reach, or the surface.</summary>
    internal double Floor(WorldGround world, double x, double z, double y, bool useVolume)
        => useVolume ? world.Volumes.Floor(x, z, y, Body.KneeHeight) : world.Surface.Height(x, z);
}
