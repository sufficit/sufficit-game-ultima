namespace Ultima.Terrain;

// One player's step over the engine's own movement, posture and support rules. No renderer takes part: a view gives
// the horizontal direction it looks at and reads the resulting PlayerSimulation.
internal sealed partial class PlayerSession
{
    /// <summary>
    /// Advances the player by one frame, in the order every view shares: the horizontal step, <paramref name="resolved"/>,
    /// the new place, then the body. <paramref name="body"/> already holds the frame's input. Returns the shared
    /// character frame, or null without a <paramref name="step"/>: a view whose body is not ready only moves it.
    /// </summary>
    /// <param name="resolved">
    /// Runs while the player is still at the old place and a dragged object already at the new one. Keep the delegate
    /// in a field: creating it here every frame would reserve memory.
    /// </param>
    internal double[]? AdvanceFrame(WorldGround world, PlayerSimulation body, PlayerDrag? drag, in PlayerBodyStep? step,
        double forwardX, double forwardZ, double delta, bool tunnels, ReadOnlySpan<double> obstacles, Action? resolved = null)
    {
        var feet = body.HeightOnGround(world);
        var walked = Step(world, body, drag, forwardX, forwardZ, delta, tunnels, obstacles);
        resolved?.Invoke();
        // The solver may reuse its array, so the distance is read before the body is solved.
        var distance = walked[3];
        body.Advance(walked[0], walked[1], walked[2], delta);
        return step is { } solve ? SolveBody(world, body, solve, feet, distance, delta, tunnels) : null;
    }

    /// <summary>
    /// Resolves the horizontal step of the frame: with an object held on the ground the player moves with it, otherwise
    /// the player walks. Returns engine x, z, body yaw and distance walked, not applied to the body yet.
    /// <paramref name="obstacles"/> are the solids around the held object.
    /// </summary>
    internal double[] Step(WorldGround world, PlayerSimulation body, PlayerDrag? drag, double forwardX, double forwardZ, double delta,
        bool tunnels, ReadOnlySpan<double> obstacles)
    {
        if (drag is null) return Walk(world, body, forwardX, forwardZ, delta, tunnels);
        if (drag.Holds(body, CanHandleCarry)) DragLoad(world, body, drag, forwardX, forwardZ, delta, tunnels, obstacles);
        return drag.Step;
    }

    /// <summary>Resolves one walking step without applying it: engine x, z, body yaw and distance walked.</summary>
    internal double[] Walk(WorldGround world, PlayerSimulation body, double forwardX, double forwardZ, double delta, bool tunnels)
        => Walk(world, body.X, body.HeightOnGround(world), body.Z, body.Yaw, forwardX, forwardZ,
            body.Axis(0), body.Axis(1), body.Axis(2), body.Axis(3), body.Input[6] != 0, delta, tunnels);

    /// <summary>
    /// Resolves one step of the player with the dragged object and applies it to the object only. The player's step is
    /// in <see cref="PlayerDrag.Step"/>, and the palms' new places in <see cref="PlayerDrag.Palms"/> after a slide.
    /// </summary>
    private void DragLoad(WorldGround world, PlayerSimulation body, PlayerDrag drag, double forwardX, double forwardZ, double delta,
        bool tunnels, ReadOnlySpan<double> obstacles)
    {
        var frame = MoveDrag(world, body.X, body.HeightOnGround(world), body.Z, drag.X, drag.Z, drag.Yaw, drag.HalfX, drag.HalfZ,
            drag.Height, drag.Y + drag.Bottom, forwardX, forwardZ, body.Input[0] + body.Input[2], body.Input[1] + body.Input[3],
            delta, tunnels, obstacles);
        drag.Take(body, frame);
    }

    /// <summary>
    /// Solves the body after its horizontal step, always in this order: facing, gait, support and jump, feet height.
    /// <paramref name="previousGroundHeight"/> is the feet height before the step. Returns the shared character frame.
    /// </summary>
    internal double[] SolveBody(WorldGround world, PlayerSimulation body, in PlayerBodyStep step, double previousGroundHeight,
        double distance, double delta, bool tunnels)
    {
        // In a conversation the engine (PlayerFacing) turns the player to the partner.
        body.Yaw = PlayerFacing.Yaw(body.Yaw, body.X, body.Z, step.Listening, step.PartnerX, step.PartnerZ,
            step.ActionX, step.ActionZ, distance, delta);
        var frame = AnimateCharacter(world, body.X, previousGroundHeight, body.Z, body.Yaw, step.Phase, step.Weight, step.Clock, step.Speech,
            step.ActionElapsed, step.ActionDuration, distance, delta, step.NameLength, step.Listening, body.Frozen,
            step.ActionBend, step.ActionReach, true, true, tunnels);
        AdvanceJump(world, body, frame, previousGroundHeight, delta, tunnels);
        body.Feet = frame[17];
        return frame;
    }

    // Ground support stays separate from jump displacement so the movement solver and
    // the ground-following camera avoid feeding the rendered height back into the jump.
    private void AdvanceJump(WorldGround world, PlayerSimulation body, double[] frame, double previousGroundHeight, double delta, bool tunnels)
    {
        var support = SolveSupport(frame, body.Yaw, PlayerSimulation.StandGap);
        body.Standing = support[2];
        var posture = AdvancePosture(world, body.X, body.Z, support[2], delta, frame[0], frame[1], tunnels);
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

    internal void ResetJump(PlayerSimulation body)
    {
        body.JumpHeight = 0;
        ResetPosture();
    }
}
