using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>
/// Player actions: duration in seconds, torso bend and arm reach in radians, and markers at
/// normalized times. The villager model package defines the same clips; these values apply when
/// the package is missing. On the dressed avatar an authored clip may replace the duration.
/// </summary>
internal static class PlayerActions
{
    internal static readonly IReadOnlyDictionary<string, ActionClip> Fallback = new Dictionary<string, ActionClip>
    {
        ["inspect"] = new(0.56, 0.17, 0.42, []),
        ["gather"] = new(0.44, 0.23, 0.84, [new("hit", 0.50, "collect"), new("sound", 0.66, "gather")]),
        ["dig"] = new(0.50, 0.34, 0.62, [new("hit", 0.50, "collect"), new("sound", 0.62, "dig")]),
    };

    /// <summary>Resolves the clip for an action, preferring the model package's clip.</summary>
    internal static ActionClip? Resolve(string name, ActionClip? model, double authoredDuration) =>
        (model ?? Fallback.GetValueOrDefault(name)) is { } clip
            ? authoredDuration > 0 ? clip with { Duration = authoredDuration } : clip
            : null;
}
