namespace Ultima.Terrain;

internal sealed partial class PlayerAuthoredLayers
{
    // Garden actions on the dressed avatar. Gather bends to pick with Farm_Harvest. Dig kneels
    // with Farm_PlantSeed. Both clips reach the lowest hand position at half their length,
    // where the villager action already places its "hit" marker.
    internal const double ActionSpeed = 1.4;
    // Fraction of the action used to blend in and out.
    private const double ActionFade = .06;
    private PlayerAuthoredPoses.Clip? _action;

    /// <summary>
    /// Selects the clip for a starting player action and returns its duration in seconds,
    /// or 0 when the action keeps the procedural gesture.
    /// </summary>
    internal double BeginAction(string name, bool naturalGait)
    {
        _action = !naturalGait ? null : name switch
        {
            "gather" => PlayerAuthoredPoses.FarmHarvest,
            "dig" => PlayerAuthoredPoses.FarmPlantSeed,
            _ => null
        };
        return _action is null ? 0 : _action.Duration / ActionSpeed;
    }

    // Writes the action layer into the overlay. Returns its weight, or 0 without an action.
    private double SampleAction(double progress, Span<double> overlay)
    {
        if (progress is < 0 or >= 1) _action = null;
        if (_action is null) return 0;
        PlayerAuthoredPoses.Sample(_action, progress * _action.Duration, overlay, loop: false);
        return Math.Clamp(Math.Min(progress, 1 - progress) / ActionFade, 0, 1);
    }
}
