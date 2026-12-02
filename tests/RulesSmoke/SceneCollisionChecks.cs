using Ultima.Terrain;

internal static class SceneCollisionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var movement = new PlayerMovement(1.75, .41, .03);
        movement.SetSceneBounds([-10, 10, -10, 10]);
        movement.SetSolidBoxes([-.05, .05, 0, 3, -2, 2, -.05, .05, 0, .2, 3, 5]);

        check("Restored poses respect the same clearance as the authored collision sweep",
            !movement.CanOccupyScenePosition(-.29, 0, 0) && movement.CanOccupyScenePosition(-.31, 0, 0) &&
            !movement.CanOccupyScenePosition(9.8, 0, 0) && movement.CanOccupyScenePosition(0, 4, 0));
        var wall = movement.Sweep(-1, .03, 0, 4, 0, 0);
        check("The shared sweep stops at a thin wall", wall.X is > -.302 and < -.30);
        var tangent = movement.Sweep(-1, .03, 0, 3, 1, 0);
        check("The shared sweep slides along the wall", tangent.X < -.30 && tangent.Z > .99);
        var doorway = movement.Sweep(-1, .03, 2.5, 4, 0, 0);
        check("The shared sweep passes through an opening", doorway.X == 3);
        var step = movement.Sweep(-1, .03, 4, 4, 0, 0);
        check("The shared sweep lets the player step onto a low solid", step.X == 3);
        var edge = movement.Sweep(8, .03, 8, 4, 0, 0);
        check("Scene bounds include character clearance", edge.X == 9.75);
        movement.SetSolidBoxes([0, .2, 0, .12, -1, 1], stepSurfaceCount: 0);
        var blocker = movement.Sweep(-1, .03, 0, 4, 0, 0);
        check("Movement-only bounds block without creating an invisible step",
            blocker.X is > -.252 and < -.25 && !movement.CanOccupyScenePosition(0, 0, 0));
        CheckPlatforms(check, movement);
        CheckTouchdown(check);
        var surface = new TerrainSurface(flatHeight: 0);
        check("The authored floor supplies the shared foot and movement height", surface.Height(0, 5) == 0);
    }

    private static void CheckTouchdown(Action<string, bool> check)
    {
        const double dt = 1d / 120, spacing = .1, shoe = .04;
        foreach (var planted in new[] { 0, 1 })
        {
            var gait = new PlayerFootContacts();
            var feet = new double[10];
            var contact = new double[4];
            gait.Begin(3, 5, 0, 0);
            feet[2] = -spacing;
            feet[6] = spacing;
            feet[3] = .045;
            feet[7] = .085;
            feet[4 * (1 - planted) + 1] = .03;
            gait.RememberFeet(feet, contact);
            gait.TouchDown();
            var offset = 4 * planted;
            var anchorZ = 5 + feet[offset + 3];
            var phase = gait.ResumePhase(0);
            var slip = 0d;
            for (var i = 1; i <= 12; i++)
            {
                var z = 5 + i * .012;
                gait.Begin(3, z, 0, .012);
                phase += .03;
                PlayerPose.FootTargets(feet, 0, phase, 1, 1.44, spacing, shoe);
                gait.Apply(feet, contact, phase, spacing, shoe, dt, softSwing: true);
                slip = Math.Max(slip, Math.Abs(z + feet[offset + 3] - anchorZ));
            }
            check($"Touchdown keeps sole {planted} at the impact point as the body moves on", slip < 1e-8);
        }
    }

    private static void CheckPlatforms(Action<string, bool> check, PlayerMovement movement)
    {
        movement.SetSolidBoxes([0, 2, .324, .416, 0, 2, 0, 2, 2.62, 2.8, 0, 2,
            0, 2, .5, .55, 0, 2], stepSurfaceCount: 2);
        const double floor = .03, top = .446, step = 1d / 120;
        check("The tabletop can catch a descent below the collision-only box while the ceiling limits the head",
            Math.Abs(movement.LandingSurface(1, 1, .60) - top) < 1e-9 &&
            double.IsNegativeInfinity(movement.LandingSurface(1, 1, .20)) &&
            double.IsNegativeInfinity(movement.LandingSurface(-.26, 1, .60)) &&
            Math.Abs(movement.LandingSurface(-.12, 1, top) - top) < 1e-9 &&
            Math.Abs(movement.JumpCeiling(1, 1, floor) - .87) < 1e-9);

        var posture = new PlayerPosture(new Random(42));
        Span<double> packet = stackalloc double[PlayerPosture.ChannelCount];
        posture.SetJumpInput(true);
        posture.SetJumpInput(false);
        var lastAirborneTuck = 1d;
        for (var i = 0; i < 120; i++)
        {
            var landing = movement.LandingSurface(i < 52 ? -.4 : i < 80 ? -.12 : 1, 1, posture.FeetAt(floor));
            posture.Advance(packet, floor, double.PositiveInfinity, step, 0, 0, landing);
            if (posture.Airborne) lastAirborneTuck = packet[6];
        }
        check("Knees extend before touchdown on elevated furniture", lastAirborneTuck < .08);
        check("A jump retains the tabletop as support after landing",
            !posture.Airborne && posture.HasElevatedFeet && Math.Abs(packet[1] - (top - floor)) < 1e-9);

        var stance = new PlayerLedgeStance();
        Span<double> soles = stackalloc double[10];
        foreach (var (x, side) in new[] { (0d, 1), (2d, -1), (1d, 0) })
        {
            for (var tick = 0; tick < 100; tick++)
            {
                soles.Clear();
                soles[2] = -.10;
                soles[6] = .10;
                stance.Update(movement, posture, soles, x, 1, 0, 0, 1.75, floor, step);
            }
            check($"Table edge x={x} loads the supported leg and flexes the free knee",
                Math.Abs(stance.Landing - top) < 1e-9 && Math.Abs(stance.Lean - side) < .001 &&
                stance.SupportingSide == side && (side > 0 ? soles[1] > .09 : soles[1] == 0) &&
                (side < 0 ? soles[5] > .09 : soles[5] == 0));
        }
        for (var i = 0; i < 100; i++)
        {
            soles.Clear();
            soles[2] = -.10;
            soles[6] = .10;
            stance.Update(movement, posture, soles, 0, 1, 0, 0, 1.75, floor, step);
        }
        var beforeRelease = soles[1];
        soles.Clear();
        soles[2] = -.10;
        soles[6] = .10;
        stance.Update(movement, posture, soles, -.20, 1, 0, 0, 1.75, floor, step);
        check("A torso overlapping the edge cannot support two shoes in empty space",
            double.IsNegativeInfinity(stance.Landing));

        check("The same free ankle starts extending smoothly as the other shoe leaves the table",
            soles[1] < beforeRelease && soles[1] > .8 * beforeRelease && soles[5] == 0);
        posture.SetJumpInput(true);
        posture.SetJumpInput(false);
        var landingTop = movement.LandingSurface(1, 1, posture.FeetAt(floor));
        // The legs load for the takeoff delay before the feet leave the surface.
        for (var i = 0; i <= (int)Math.Ceiling(PlayerPosture.TakeoffDelay / step); i++)
            posture.Advance(packet, floor, double.PositiveInfinity, step, 0, 0, landingTop);
        check("A second jump launches from the elevated surface", posture.Airborne && posture.FeetAt(floor) > top);

        for (var i = 0; i < 140; i++)
            posture.Advance(packet, floor, double.PositiveInfinity, step, 0, 0,
                movement.LandingSurface(1, 1, posture.FeetAt(floor)));
        posture.Advance(packet, floor, double.PositiveInfinity, step, 0, 0);
        check("A passive drop begins in the departing stance without a jump tuck", packet[6] < .001);
        var fallsFromLedge = posture.Airborne && posture.FeetAt(floor) > floor;
        for (var i = 0; i < 65; i++) posture.Advance(packet, floor, double.PositiveInfinity, step, 0, 0);
        check("Walking off a platform falls from the old height and settles at floor level",
            fallsFromLedge && !posture.Airborne && packet[1] == 0);
    }
}
