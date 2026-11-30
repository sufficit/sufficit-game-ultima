namespace Ultima.Terrain;

/// <summary>
/// Upper-body gestures chosen with H. Each press advances folded arms, talking, yes and no,
/// then returns to none. Walking, jumping or leaving the standing posture ends a gesture.
/// Yes plays once. The others loop.
/// </summary>
internal sealed class PlayerGestures
{
    internal static readonly PlayerAuthoredPoses.Clip[] Sequence =
    [
        PlayerAuthoredPoses.IdleFoldArms, PlayerAuthoredPoses.IdleTalking, PlayerAuthoredPoses.Yes, PlayerAuthoredPoses.IdleNo
    ];
    // Blend rate per second toward the selected gesture.
    private const double BlendRate = 7;
    private int _index = -1;

    internal PlayerAuthoredPoses.Clip? Shown { get; private set; }
    internal double Weight { get; private set; }
    /// <summary>Seconds since the shown gesture started.</summary>
    internal double Clock { get; private set; }
    internal bool Active => _index >= 0;

    internal void Next()
    {
        _index = _index + 1 < Sequence.Length ? _index + 1 : -1;
        if (_index < 0) return;
        if (Weight == 0 || Shown != Sequence[_index]) Clock = 0;
        Shown = Sequence[_index];
    }

    internal void Stop() => _index = -1;

    internal void Advance(double delta, bool allowed)
    {
        var step = Math.Clamp(delta, 0, .05);
        if (!allowed) Stop();
        Clock += step;
        if (_index >= 0 && Shown == PlayerAuthoredPoses.Yes && Clock >= Shown.Duration) Stop();
        var target = _index >= 0 ? 1 : 0;
        Weight += (target - Weight) * (1 - Math.Exp(-BlendRate * step));
        if (Math.Abs(Weight - target) < .001) Weight = target;
        if (Weight == 0 && _index < 0) (Shown, Clock) = (null, 0);
    }

    internal void Reset() => (_index, Shown, Weight, Clock) = (-1, null, 0, 0);
}
