using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>The action a player is playing, such as digging or gathering: its clip, its time and the point it reaches for.</summary>
internal sealed class PlayerActionRun
{
    /// <summary>The clip being played, or null.</summary>
    internal ActionClip? Clip { get; private set; }

    /// <summary>Seconds since the action began.</summary>
    internal double Elapsed { get; private set; }

    /// <summary>The point the body turns to, in engine axes; not a number without an action.</summary>
    internal double X { get; private set; } = double.NaN;

    /// <inheritdoc cref="X"/>
    internal double Z { get; private set; } = double.NaN;

    internal bool Active => Clip is not null;

    /// <summary>0 to 1 for the authored pose, or -1 without an action.</summary>
    internal double Progress => Clip is { Duration: > 0 } clip ? Math.Clamp(Elapsed / clip.Duration, 0, 1) : -1;

    /// <summary>Starts a clip towards a point. It replaces one still playing, so a quick second dig is not lost.</summary>
    internal void Begin(ActionClip clip, double x, double z) => (Clip, Elapsed, X, Z) = (clip, 0, x, z);

    /// <summary>
    /// Takes the time the character frame reached and returns the markers crossed since the previous one. The action
    /// ends when the clip is over.
    /// </summary>
    internal ActionMarker[] Advance(double elapsed, double previous, double progress)
    {
        if (Clip is not { } clip) return [];
        Elapsed = elapsed;
        ActionMarker[] crossed = clip.Markers.Length > 0 && progress > previous
            ? Array.ConvertAll(AnimationTimeline.Crossed(previous, progress, false, Array.ConvertAll(clip.Markers, marker => marker.Time)),
                index => clip.Markers[index])
            : [];
        if (progress >= 1) End();
        return crossed;
    }

    /// <summary>Stops the action without sending its remaining markers, as when a new scene sets the player up.</summary>
    internal void End() => (Clip, X, Z) = (null, double.NaN, double.NaN);
}
