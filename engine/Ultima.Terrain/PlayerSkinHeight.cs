namespace Ultima.Terrain;

internal sealed class PlayerSkinHeight
{
    // Metres the walking hips sit below the standing support on the level path used at running pace.
    internal const double FlatDip = .060;
    // Metres below the standing support at the top of the vault, so the stance knee keeps a small
    // bend instead of locking as the body passes over the foot, and the deepest dip allowed.
    internal const double VaultTopDip = .008, VaultBottomDip = .090;
    // Share of the geometric drop of two straight legs that the hips follow. Slightly above 1 leaves
    // reach in reserve at the widest point of the stride, where a foot target on a slope would
    // otherwise pull the hips down within one frame.
    internal const double VaultDepth = .82;
    private double _height = double.NaN;

    internal void Reset() => _height = double.NaN;

    /// <summary>
    /// Pace factor of the vault: 1 up to the walking pace, 0 from the running pace on. Running is a
    /// bouncing gait whose hips are lowest over the stance foot, so it keeps the flat path.
    /// Speeds are metres per second.
    /// </summary>
    internal static double VaultWeight(double speed, double walkingSpeed, double runningSpeed)
    {
        var pace = Math.Clamp((speed - walkingSpeed) / Math.Max(1e-6, runningSpeed - walkingSpeed), 0, 1);
        return 1 - pace * pace * (3 - 2 * pace);
    }

    /// <summary>
    /// Metres the hips of two straight legs of <paramref name="legLength"/> sit below their full
    /// height when the ankles are <paramref name="spread"/> metres apart along the travel direction.
    /// </summary>
    internal static double VaultDrop(double spread, double legLength)
    {
        var half = Math.Min(Math.Abs(spread) / 2, legLength * .95);
        return legLength - Math.Sqrt(legLength * legLength - half * half);
    }

    // Keep the presentation root independent of cyclic changes to the gameplay
    // root. Limit its height to the reach of the shorter available leg chain.
    // vault (0 to 1) lets the walking hips rise over the stance leg and sink between steps, as a
    // walking body does: the target follows vaultDrop, the drop computed from the ankle spread,
    // which changes smoothly through the stride.
    internal double Advance(double root, double support, double gaitWeight, double maximumShift, double delta,
        double vault = 0, double vaultDrop = 0)
    {
        // Leave reach in reserve through the stride instead of dipping only
        // when a support leg reaches full extension.
        var flat = support - FlatDip * gaitWeight;
        var arc = support - Math.Min(VaultBottomDip, VaultTopDip + VaultDepth * vaultDrop);
        vault = Math.Clamp(vault, 0, 1) * Math.Clamp(gaitWeight, 0, 1);
        var target = flat + (arc - flat) * vault;
        if (!double.IsFinite(_height) || Math.Abs(target - _height) > .60) _height = target;
        // The vault repeats at about 2.7 Hz; the level path's rate would halve it and delay its peak.
        var rate = 10 + 20 * vault;
        _height += (target - _height) * (1 - Math.Exp(-rate * Math.Clamp(delta, 0, .05)));
        _height = Math.Clamp(_height, root - .18, root + Math.Max(-.18, maximumShift));
        return _height - root;
    }
}
