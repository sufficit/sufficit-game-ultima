namespace Ultima.Terrain;

// The player's step over the engine's own movement, posture and support rules. No renderer takes part: a view gives
// the horizontal direction it looks at and reads the resulting PlayerSimulation.
internal static partial class BrowserExports
{
    /// <summary>Copies the combined keys, touch and gamepad frame into the simulation.</summary>
    internal static void ReadPlayerInput(PlayerSimulation body) => ReadPlayerInput().CopyTo(body.Input, 0);

    /// <summary>Resolves one walking step without applying it: engine x, z, body yaw and distance walked.</summary>
    internal static double[] WalkPlayer(PlayerSimulation body, double forwardX, double forwardZ, double delta, bool tunnels)
        => MovePlayer(body.X, body.HeightOnGround(Height), body.Z, body.Yaw, forwardX, forwardZ,
            body.Axis(0), body.Axis(1), body.Axis(2), body.Axis(3), body.Input[6] != 0, delta, tunnels);

    /// <summary>
    /// Resolves one step of the player with the dragged object and applies it to the object only. The answer is
    /// MoveGardenDrag's; the player's step is in <see cref="PlayerDrag.Step"/>.
    /// </summary>
    internal static double[] DragPlayer(PlayerSimulation body, PlayerDrag drag, double forwardX, double forwardZ, double delta,
        bool tunnels, double[] obstacles)
    {
        var frame = MoveGardenDrag(body.X, body.HeightOnGround(Height), body.Z, drag.X, drag.Z, drag.Yaw, drag.HalfX, drag.HalfZ,
            drag.Height, drag.Y + drag.Bottom, forwardX, forwardZ, body.Input[0] + body.Input[2], body.Input[1] + body.Input[3],
            delta, tunnels, obstacles);
        drag.Take(body, frame);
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
}
