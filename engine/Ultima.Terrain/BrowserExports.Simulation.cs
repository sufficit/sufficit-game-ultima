namespace Ultima.Terrain;

// The player's step over the engine's own movement, posture and support rules. No renderer takes part: a view gives
// the horizontal direction it looks at and reads the resulting PlayerSimulation.
internal static partial class BrowserExports
{
    /// <summary>Copies the combined keys, touch and gamepad frame into the simulation.</summary>
    internal static void ReadPlayerInput(PlayerSimulation body) => ReadPlayerInput().CopyTo(body.Input, 0);

    /// <summary>
    /// Resolves the horizontal step of the frame: with an object held on the ground the player moves with it, otherwise
    /// the player walks. Returns engine x, z, body yaw and distance walked, not applied to the body yet.
    /// <paramref name="obstacles"/> are the solids around the held object.
    /// </summary>
    internal static double[] StepPlayer(PlayerSimulation body, PlayerDrag? drag, double forwardX, double forwardZ, double delta,
        bool tunnels, double[] obstacles)
    {
        if (drag is null) return WalkPlayer(body, forwardX, forwardZ, delta, tunnels);
        if (drag.Holds(body, CanHandleCarry())) DragPlayer(body, drag, forwardX, forwardZ, delta, tunnels, obstacles);
        return drag.Step;
    }

    /// <summary>Resolves one walking step without applying it: engine x, z, body yaw and distance walked.</summary>
    internal static double[] WalkPlayer(PlayerSimulation body, double forwardX, double forwardZ, double delta, bool tunnels)
        => MovePlayer(body.X, body.HeightOnGround(Height), body.Z, body.Yaw, forwardX, forwardZ,
            body.Axis(0), body.Axis(1), body.Axis(2), body.Axis(3), body.Input[6] != 0, delta, tunnels);

    /// <summary>
    /// Resolves one step of the player with the dragged object and applies it to the object only. The player's step is
    /// in <see cref="PlayerDrag.Step"/>, and the palms' new places in <see cref="PlayerDrag.Palms"/> after a slide.
    /// </summary>
    private static void DragPlayer(PlayerSimulation body, PlayerDrag drag, double forwardX, double forwardZ, double delta,
        bool tunnels, double[] obstacles)
    {
        var frame = MoveGardenDrag(body.X, body.HeightOnGround(Height), body.Z, drag.X, drag.Z, drag.Yaw, drag.HalfX, drag.HalfZ,
            drag.Height, drag.Y + drag.Bottom, forwardX, forwardZ, body.Input[0] + body.Input[2], body.Input[1] + body.Input[3],
            delta, tunnels, obstacles);
        drag.Take(body, frame);
    }

    /// <summary>
    /// Solves the body after its horizontal step, always in this order: facing, gait, support and jump, feet height.
    /// <paramref name="previousGroundHeight"/> is the feet height before the step. Returns the shared character frame.
    /// </summary>
    internal static double[] SolvePlayerBody(PlayerSimulation body, in PlayerBodyStep step, double previousGroundHeight,
        double distance, double delta, bool tunnels)
    {
        // In a conversation the engine (PlayerFacing) turns the player to the partner.
        body.Yaw = CharacterFacingYaw(body.Yaw, body.X, body.Z, step.Listening, step.PartnerX, step.PartnerZ,
            step.ActionX, step.ActionZ, distance, delta);
        var frame = AnimateCharacter(body.X, previousGroundHeight, body.Z, body.Yaw, step.Phase, step.Weight, step.Clock, step.Speech,
            step.ActionElapsed, step.ActionDuration, distance, delta, step.NameLength, step.Listening, body.Frozen,
            step.ActionBend, step.ActionReach, true, true, tunnels);
        AdvancePlayerJump(body, frame, previousGroundHeight, delta, tunnels);
        body.Feet = frame[17];
        return frame;
    }

    // Ground support stays separate from jump displacement so the movement solver and
    // the ground-following camera avoid feeding the rendered height back into the jump.
    internal static void AdvancePlayerJump(PlayerSimulation body, double[] frame, double previousGroundHeight, double delta, bool tunnels)
    {
        var support = SolvePlayerSupport(frame, body.Yaw, PlayerSimulation.StandGap);
        body.Standing = support[2];
        var posture = AdvancePlayerPosture(body.X, body.Z, support[2], delta, frame[0], frame[1], tunnels);
        posture.CopyTo(body.Posture, 0);
        body.JumpHeight = posture[1];
        if (posture[2] <= 0 && support[0] <= frame[27] && support[1] <= frame[32]) return;

        // Replace only the ground height and leg pitches. Rolls, yaws and swivels remain
        // in the character frame, where the rig reads them.
        var legs = SolveSupportedLegs(frame[24], previousGroundHeight, delta,
            frame[28], frame[29], frame[27], support[0], frame[33], frame[34], frame[32], support[1],
            frame[35], frame[36], frame[41], frame[42], posture[2]);
        legs.AsSpan(0, 7).CopyTo(frame.AsSpan(17, 7));
    }

    internal static void ResetPlayerJump(PlayerSimulation body)
    {
        body.JumpHeight = 0;
        ResetPlayerPosture();
    }

    /// <summary>
    /// Advances the camera after the body's step: orbit, pitch limits, zoom easing and the floor it follows. A view with
    /// a fixed target stops here; the others continue with <see cref="SolvePlayerCamera"/>.
    /// </summary>
    internal static void AdvancePlayerCamera(PlayerSimulation body, PlayerCameraRig camera, double maxZoom, double delta)
    {
        // The floor under the player: the feet once the character frame solved them (a tunnel gallery), else the ground.
        var floor = double.IsFinite(body.Feet) ? body.Feet - PlayerSimulation.StandGap : Height(body.X, body.Z);
        camera.Take(AdvanceCamera(camera.Alpha, camera.Beta, camera.Radius, maxZoom, delta, body.Frozen, body.Axis(4), body.Axis(5),
            camera.DragX, camera.DragY, camera.Wheel, floor), floor);
    }

    /// <summary>Places the camera's eye and target around the body, shortened by what <paramref name="reach"/> finds.</summary>
    internal static void SolvePlayerCamera(PlayerSimulation body, PlayerCameraRig camera, PlayerCameraReach reach)
        => camera.Solve(body, PlayerCameraTrace.EyeOffset(_player.Body.EyeHeight, 0, 0), reach);
}
