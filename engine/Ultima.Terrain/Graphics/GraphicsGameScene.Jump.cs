namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Standing height under both soles (SolvePlayerSupport), foot gap included and free of the gait's own dip.
    private double _standing = double.NaN;

    private double PlayerStandingHeight => double.IsFinite(_feet) && double.IsFinite(_standing) ? _standing : PlayerHeightOnGround;

    // Ground support stays separate from jump displacement so the movement solver and
    // the ground-following camera avoid feeding the rendered height back into the jump.
    private void AdvancePlayerJump(double[] frame, double previousGroundHeight, double delta, bool tunnels)
    {
        var support = BrowserExports.SolvePlayerSupport(frame, _yaw, StandGap);
        _standing = support[2];
        var posture = BrowserExports.AdvancePlayerPosture(_x, _z, support[2], delta, frame[0], frame[1], tunnels);
        posture.CopyTo(_posture, 0);
        _jumpHeight = posture[1];
        if (posture[2] <= 0 && support[0] <= frame[27] && support[1] <= frame[32]) return;

        // Replace only the ground height and leg pitches. Rolls, yaws and swivels remain
        // in the character frame, where the Graphics rig reads them.
        var legs = BrowserExports.SolveSupportedLegs(frame[24], previousGroundHeight, delta,
            frame[28], frame[29], frame[27], support[0], frame[33], frame[34], frame[32], support[1],
            frame[35], frame[36], frame[41], frame[42], posture[2]);
        legs.AsSpan(0, 7).CopyTo(frame.AsSpan(17, 7));
    }

    private void ResetPlayerJump()
    {
        _jumpHeight = 0;
        BrowserExports.ResetPlayerPosture();
    }
}
