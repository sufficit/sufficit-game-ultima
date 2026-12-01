namespace Ultima.Terrain;

/// <summary>Selection, lift timing, pose and ground placement for one physical garden object.</summary>
internal sealed class WorldCarry
{
    internal const int CandidateStride = 7, ObstacleStride = 6;
    private const double Reach = 1.34, PlaceClearance = .52, MaximumGroundDelta = .27;
    private double _elapsed, _duration;

    /// <summary>
    /// Each candidate is centre XYZ, horizontal reach allowance, largest dimension, height and kind.
    /// The renderer supplies visible, accessible candidates in stable order. Returns best index or -1.
    /// </summary>
    internal static int Select(double x, double y, double z, double yaw, ReadOnlySpan<double> candidates)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var best = -1;
        var bestScore = double.PositiveInfinity;
        for (var i = 0; i + CandidateStride <= candidates.Length; i += CandidateStride)
        {
            var dx = candidates[i] - x;
            var dy = candidates[i + 1] - y;
            var dz = candidates[i + 2] - z;
            var distance = double.Hypot(dx, dz);
            var along = sin * dx + cos * dz;
            var cross = cos * dx - sin * dz;
            var allowance = Math.Clamp(candidates[i + 3], 0, .48);
            var kind = candidates[i + 6];
            if (kind is not (1 or 2) || candidates[i + 4] > 3.05 || candidates[i + 5] > 1.03 ||
                dy is < -.45 or > .92 || distance > Reach + allowance || along < .12 && distance > .28 ||
                Math.Abs(cross) > .52 + .45 * Math.Max(0, along) + allowance) continue;
            var score = Math.Max(0, distance - allowance) + Math.Abs(cross) * .45 + Math.Abs(dy) * .22;
            if (!(score < bestScore)) continue;
            best = i / CandidateStride;
            bestScore = score;
        }
        return best;
    }

    internal bool Active => _duration > 0;
    internal bool Attached => Active && _elapsed >= _duration * .48;
    internal double Effort { get; private set; }

    /// <summary>Two-handed lifting capacity in kilograms. Arm scale describes the body profile, and vigor is normalized.</summary>
    internal static double Capacity(double bodyMass, double armScale, double vigor) =>
        bodyMass * .68 * Math.Clamp(armScale, .7, 1.4) * (.8 + .2 * Math.Clamp(vigor, 0, 1));

    internal bool TryBegin(int kind, double mass, double capacity)
    {
        if (Active || kind is not (1 or 2) || !double.IsFinite(mass) || mass <= 0 ||
            !double.IsFinite(capacity) || mass > capacity) return false;
        Effort = WorldAssetPhysics.Weight(mass) / WorldAssetPhysics.Weight(capacity);
        _elapsed = 0;
        _duration = (kind == 2 ? .72 : .56) + .72 * Effort;
        return true;
    }

    internal void End() => (_elapsed, _duration, Effort) = (0, 0, 0);

    // The walk slows under load. Near capacity the available running pace converges on walking pace.
    internal static double LoadedSpeed(double walk, double requested, double effort) =>
        (requested - Math.Max(0, requested - walk) * PlayerPose.SmoothStep(.20, .84, effort)) * (1 - .39 * effort);

    internal static double JumpScale(double effort) => 1 - .42 * effort;

    /// <summary>Returns attachment, torso bend, shoulder pitch, elbow pitch, arm blend, lift blend, wrist pitch and curl.</summary>
    internal void Advance(double delta, Span<double> pose)
    {
        _elapsed = Math.Min(_duration, _elapsed + Math.Max(0, delta));
        var progress = Active ? _elapsed / _duration : 0;
        var grip = PlayerPose.SmoothStep(.36, .85, progress);
        var bend = .59 * Math.Sin(Math.PI * progress);
        pose[0] = Attached ? 1 : 0;
        pose[1] = bend * (1 + .12 * Effort) - .095 * Effort * grip;
        pose[2] = -.16 - .10 * grip;
        pose[3] = -.18 - .95 * grip;
        pose[4] = PlayerPose.SmoothStep(0, .26, progress);
        pose[5] = PlayerPose.SmoothStep(.48, 1, progress);
        pose[6] = .04;
        pose[7] = (.26 + .18 * Effort) * grip;
    }

    /// <summary>Drop centre and horizontal half extents for an object held across the avatar's front.</summary>
    internal static double[] DropSite(double x, double z, double yaw, double halfX, double halfZ)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var depth = Math.Min(halfX, halfZ);
        var distance = PlaceClearance + depth;
        var rotation = yaw + (halfZ > halfX ? Math.PI / 2 : 0);
        return [x + sin * distance, z + cos * distance, rotation,
            Math.Abs(cos) * Math.Max(halfX, halfZ) + Math.Abs(sin) * depth,
            Math.Abs(sin) * Math.Max(halfX, halfZ) + Math.Abs(cos) * depth];
    }

    /// <summary>Returns the footing height, or NaN for uneven terrain, a ledge, or another solid object.</summary>
    internal static double DropHeight(double x, double z, double halfX, double halfZ, double height, double feet,
        ReadOnlySpan<double> ground, ReadOnlySpan<double> obstacles)
    {
        if (ground.Length != 5) return double.NaN;
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        foreach (var level in ground)
        {
            if (!double.IsFinite(level)) return double.NaN;
            min = Math.Min(min, level);
            max = Math.Max(max, level);
        }
        if (max - min > MaximumGroundDelta || Math.Abs(max - feet) > .42) return double.NaN;
        for (var i = 0; i + ObstacleStride <= obstacles.Length; i += ObstacleStride)
        {
            if (obstacles[i + 4] >= max + height || obstacles[i + 5] <= max + .035) continue;
            if (x + halfX > obstacles[i] && x - halfX < obstacles[i + 1] &&
                z + halfZ > obstacles[i + 2] && z - halfZ < obstacles[i + 3]) return double.NaN;
        }
        return max;
    }
}
