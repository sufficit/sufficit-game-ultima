namespace Ultima.Terrain;

/// <summary>The standing guide: its fixed place, and the heading that turns to the player during a conversation.</summary>
internal sealed class WorldGuide
{
    internal static double X => WorldCast.Current.GuideX;
    internal static double Z => WorldCast.Current.GuideZ;

    internal double Yaw { get; private set; }

    internal static double Height(WorldGround ground) => ground.Surface.Height(X, Z) + PlayerSimulation.StandGap;

    /// <summary>How high the ring that marks the guide's place lies: just above the ground, so the two do not overlap.</summary>
    internal static double RingHeight(WorldGround ground) => ground.Surface.Height(X, Z) + .06;

    /// <summary>
    /// One frame: the guide breathes in place and turns to the player while listening. The array belongs to the
    /// session and is written again by its next call.
    /// </summary>
    internal double[] Advance(PlayerSession session, WorldGround ground, bool listening, double playerX, double playerZ,
        double phase, double weight, double clock, double speech, double delta, int nameLength)
    {
        Yaw = PlayerFacing.Yaw(Yaw, X, Z, listening, listening ? playerX : double.NaN, listening ? playerZ : double.NaN,
            double.NaN, double.NaN, 0, delta);
        return session.AnimateCharacter(ground, X, Height(ground), Z, Yaw, phase, weight, clock, speech, 0, 0, 0, delta,
            nameLength, listening, false, 0, 0, false, false, false);
    }
}
