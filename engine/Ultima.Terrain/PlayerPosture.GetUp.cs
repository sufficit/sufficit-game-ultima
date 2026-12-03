namespace Ultima.Terrain;

// Standing up from lying on the back plays the authored LayToIdle clip. The supine pose drops at
// once because the clip starts in the same layout, and the player cannot move until it ends.
internal sealed partial class PlayerPosture
{
    // Seconds; the authored clip's length at its source speed.
    internal static double GetUpDuration => PlayerAuthoredPoses.LayToIdle.Duration;
    private double _getUp = -1;

    /// <summary>Progress of standing up from 0 to 1, or -1 when not standing up.</summary>
    internal double GetUpProgress => _getUp < 0 ? -1 : Math.Min(1, _getUp / GetUpDuration);
    internal bool GettingUp => _getUp >= 0;

    // Called when the target leaves Lying for Standing.
    private void BeginGetUp()
    {
        if (_backPhase < 1 || _crawl > .1) return;
        _backPhase = _floorFlex = 0;
        _getUp = 0;
        _prone = 0;
    }

    private void AdvanceGetUp(double step)
    {
        if (_getUp < 0) return;
        _getUp += step;
        if (_getUp >= GetUpDuration || Target != Kind.Standing) _getUp = -1;
    }
}
