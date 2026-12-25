using Ultima.Terrain;

namespace Ultima.Environments;

/// <summary>The distances, in metres, and messages one environment changes; what it leaves out stays as it was.</summary>
public sealed record RuleSettings(double? TalkRadius = null, double? LanternReach = null, double? LanternReachHeight = null,
    double? MapRange = null, string? TooFar = null, string? AlreadyCollected = null)
{
    internal bool IsValid() =>
        new[] { TalkRadius, LanternReach, LanternReachHeight, MapRange }.All(distance => distance is null or (>= 0 and <= 400)) &&
        new[] { TooFar, AlreadyCollected }.All(text => text is null || (!string.IsNullOrWhiteSpace(text) && text.Length <= 160));

    internal WorldRules Apply(WorldRules rules) => new(TalkRadius ?? rules.TalkRadius, LanternReach ?? rules.LanternReach,
        LanternReachHeight ?? rules.LanternReachHeight, MapRange ?? rules.MapRange, TooFar ?? rules.TooFar,
        AlreadyCollected ?? rules.AlreadyCollected);
}
