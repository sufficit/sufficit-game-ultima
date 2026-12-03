namespace Ultima.Terrain;

internal sealed partial class PlayerPosture
{
    private double _frontPhase, _backPhase, _frontBrace, _backBrace, _floorFlex;

    // Normalized, reversible travel. Knees and hips flex before the torso reaches the
    // floor, then extend as the player's weight transfers onto the forearms or back.
    private void AdvanceFloorPose(double step)
    {
        _frontPhase = AdvancePhase(_frontPhase, Target == Kind.Crawling, step / 1.12);
        _backPhase = AdvancePhase(_backPhase, Target == Kind.Lying, step / 1.38);
        _crawl = PlayerPose.SmoothStep(0, 1, _frontPhase);
        var back = PlayerPose.SmoothStep(.18, 1, _backPhase);
        _prone = _crawl + (1 - _crawl) * back;
        _frontBrace = Flexion(_frontPhase);
        _backBrace = Flexion(_backPhase);
        _floorFlex = Math.Max(.70 * _frontBrace, .92 * _backBrace);
    }

    private static double AdvancePhase(double phase, bool descending, double step) =>
        Math.Clamp(phase + (descending ? step : -step), 0, 1);

    private static double Flexion(double phase) =>
        PlayerPose.SmoothStep(0, .42, phase) * (1 - PlayerPose.SmoothStep(.46, 1, phase));
}
