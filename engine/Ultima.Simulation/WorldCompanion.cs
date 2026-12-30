namespace Ultima.Terrain;

/// <summary>
/// The wandering companion: where it stands, where it faces and whether it patrols or listens to the player.
/// A view only draws the returned character frame and reports where the drawn feet rest.
/// </summary>
internal sealed class WorldCompanion
{
    private double _heading;
    private bool _listening;

    internal static double HomeX => WorldCast.Current.CompanionHomeX;
    internal static double HomeZ => WorldCast.Current.CompanionHomeZ;

    internal double X { get; private set; } = HomeX;
    internal double Y { get; private set; } = double.NaN;
    internal double Z { get; private set; } = HomeZ + PlayerCompanionMotion.PatrolRadius;
    internal double Yaw { get; private set; } = Math.PI / 2;

    /// <summary>Puts the companion on the ground where it is.</summary>
    internal void Stand(WorldGround ground) => Y = ground.Surface.Height(X, Z) + PlayerSimulation.StandGap;

    /// <summary>
    /// One frame. Talking to the player, the companion stops its patrol and turns to listen; otherwise it walks
    /// around its home. The array belongs to the session and is written again by its next call.
    /// </summary>
    internal double[] Advance(PlayerSession session, WorldGround ground, bool talking, double playerX, double playerZ,
        double phase, double weight, double clock, double speech, double delta, int nameLength)
    {
        _listening = talking;
        if (talking)
        {
            Yaw = PlayerFacing.Yaw(Yaw, X, Z, true, playerX, playerZ, double.NaN, double.NaN, 0, delta);
            return session.AnimateCharacter(ground, X, Y, Z, Yaw, phase, weight, clock, speech, 0, 0, 0, delta,
                nameLength, true, false, 0, 0, true, false, false);
        }
        var frame = session.AnimateCompanion(ground, X, Y, Z, Yaw, phase, weight, clock, speech, delta, nameLength,
            HomeX, HomeZ, _heading);
        (X, Z, Yaw, _heading) = (frame[24], frame[25], frame[26], frame[27]);
        return frame;
    }

    /// <summary>
    /// The height the drawn feet gave, or NaN without one: a listener keeps its height and a walker takes the ground's.
    /// </summary>
    internal void Rest(double feet, WorldGround ground)
    {
        if (double.IsFinite(feet)) Y = feet;
        else if (!_listening) Stand(ground);
    }
}
