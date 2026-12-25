namespace Ultima.Terrain;

// What holds one player up: posture and jump, the supports under both soles and the legs that reach them.
internal sealed partial class PlayerSession
{
    private readonly double[] _postureFrame = new double[PlayerPosture.ChannelCount];
    private readonly double[] _support = new double[3];
    private readonly double[] _supportedLegs = new double[9];
    // Created once: a method group would reserve a delegate on every call.
    private Func<double, double, double, bool>? _canStep;

    /// <summary>Stands the player up again; a held load keeps its weight on the jump.</summary>
    internal void ResetPosture() => ResetPosture(WorldCarry.JumpScale(Carry.Effort));

    /// <summary>Advances posture and jump over the given support; see <see cref="PlayerPosture"/> for the channels.</summary>
    internal double[] AdvancePosture(WorldGround world, double x, double z, double support, double delta, double phase, double weight,
        bool hasTunnels)
    {
        var feet = Posture.FeetAt(support);
        var ceiling = !Posture.NeedsJumpCeiling ? double.PositiveInfinity
            : hasTunnels && world.Volumes.Near(x, z) ? support : Movement.JumpCeiling(x, z, feet);
        var landing = Posture.HasElevatedFeet ? Ledge.Landing : double.NegativeInfinity;
        if (Movement.Speed > .05) Posture.StopDancing();
        // A request on the ground probes the slope behind the player. The ledge jump keeps the travel of its last
        // grounded step: the probe would now sample the floor below the edge.
        PlayerJumpApproach approach = !Posture.JumpPending ? default
            : Posture.Airborne ? Movement.LedgeJumpApproach()
            : Movement.JumpApproach(x, z, support, Posture.HasElevatedFeet, world.Surface, world.Volumes, hasTunnels);
        var poweredFlight = Posture.PoweredFlight;
        var wasAirborne = Posture.Airborne;
        Posture.Advance(_postureFrame, support, ceiling, delta, phase, weight, landing, approach);
        if (wasAirborne && !Posture.Airborne) Feet.TouchDown(poweredFlight);
        Movement.SetAirborne(Posture.Airborne);
        Movement.SpeedScale = Posture.SpeedScale;
        return _postureFrame;
    }

    /// <summary>Support height under a sole, at least <paramref name="ground"/>; NaN as yaw queries its centre only.</summary>
    internal double StepSurfaceAt(double x, double z, double ground, double yaw)
        => StepSurfaces.At(x, z, ground, yaw, Body.Height, Body.KneeHeight + .01,
            _canStep ??= (minY, maxY, floor) => Movement.CanStep(minY, maxY, floor));

    /// <summary>
    /// Supports under both soles of the character frame and the camera floor: [left, right, camera floor] in metres.
    /// The camera follows the ground and platforms under both feet, without the hip's motion;
    /// <paramref name="footGap"/> is the sole clearance added to it.
    /// </summary>
    internal double[] SolveSupport(double[] frame, double facing, double footGap)
    {
        double ground = frame[24], leftFloor = frame[27], rightFloor = frame[32];
        var left = StepSurfaceAt(frame[25], frame[26], leftFloor, facing + frame[39]);
        var right = StepSurfaceAt(frame[30], frame[31], rightFloor, facing + frame[40]);
        var platform = left > leftFloor && right > rightFloor ? Math.Min(left, right) : ground;
        (_support[0], _support[1], _support[2]) = (left, right, Math.Max(ground, platform) + footGap);
        return _support;
    }

    private double MatchFootToSlope(TerrainSurface surface, double x, double z, double yaw, double ground, ref double pitch)
    {
        var reach = .165 * Body.Height / 1.75;
        var dx = Math.Sin(yaw) * reach;
        var dz = Math.Cos(yaw) * reach;
        var toe = surface.Height(x + dx, z + dz);
        var heel = surface.Height(x - dx, z - dz);
        if (Math.Max(Math.Abs(toe - ground), Math.Abs(heel - ground)) < .001) return ground;
        var inclination = Math.Atan2(heel - toe, 2 * reach);
        // Steep lips are handled separately by the obstacle support query.
        pitch += Math.Clamp(inclination, -.32, .32);
        var tiltedRise = Math.Sin(pitch) * reach;
        // Match the surface under both ends of the sole while keeping the
        // ankle target in its planted world-space position.
        return Math.Max(ground, Math.Max(toe + tiltedRise, heel - tiltedRise));
    }

    internal double[] SolveSupportedLegs(double ground, double previousY, double delta,
        double leftForward, double leftLift, double leftFloor, double leftSupport,
        double rightForward, double rightLift, double rightFloor, double rightSupport, double leftPitch, double rightPitch,
        double leftLateral, double rightLateral, double bodyDrop = 0)
    {
        PlayerPose.SolveLegs(_supportedLegs, ground, previousY, delta, Body.FloorOffset, Body.HipHeight, Body.FemurLength, AnkleOffset,
            leftForward, leftLift, leftSupport, leftSupport > leftFloor,
            rightForward, rightLift, rightSupport, rightSupport > rightFloor,
            leftSupport > leftFloor ? 0 : leftPitch, rightSupport > rightFloor ? 0 : rightPitch,
            leftLateral, rightLateral, Body.TibiaLength, bodyDrop);
        // Platforms and crouches set the pelvis directly; the swing easing resumes from here.
        SwingEase.Remember(_supportedLegs[0], ground);
        return _supportedLegs;
    }
}
