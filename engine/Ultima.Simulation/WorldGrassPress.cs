namespace Ultima.Terrain;

/// <summary>One step on the grass: where it stands, the way the shoe points (east, north) and how much still weighs.</summary>
internal readonly record struct WorldGrassStep(float X, float Y, float Z, double East, double North, float Load);

/// <summary>
/// Shoes flattening the grass: which steps still hold it down, how fast it rises and which step gives way to a new one.
/// The support and recovery rules are those of <c>GrassFootprints</c>, with one press per step instead of a pressure grid.
/// </summary>
/// <param name="capacity">Most steps at once.</param>
internal sealed class WorldGrassPress(int capacity)
{
    // A planted shoe refreshes its press instead of adding one for every sample.
    private const float SameStep = .12f;
    private readonly List<WorldGrassStep> _steps = new(capacity);

    /// <summary>The steps still holding the grass down.</summary>
    internal IReadOnlyList<WorldGrassStep> Steps => _steps;

    /// <summary>Lets the grass rise again: 1.6 s when dry, up to 6 s when soaked.</summary>
    internal void Advance(double elapsed, double wetness)
    {
        var recovery = (float)(Math.Max(0, elapsed) / (1.6 + 4.4 * Math.Clamp(wetness, 0, 1)));
        for (var i = _steps.Count - 1; i >= 0; i--)
        {
            var load = _steps[i].Load - recovery;
            if (load <= 0) _steps.RemoveAt(i);
            else _steps[i] = _steps[i] with { Load = load };
        }
    }

    /// <summary>Presses under a sole [x, y, z, east, north], when it stands on the ground.</summary>
    internal void Touch(ReadOnlySpan<double> sole, double ground)
    {
        var gap = sole[1] - ground;
        if (!(gap is >= -.09 and <= .075)) return;
        var load = (float)(1 - Math.Clamp((gap - .035) / .04, 0, 1));
        if (load <= 0) return;
        var step = new WorldGrassStep((float)sole[0], (float)ground, (float)sole[2], sole[3], sole[4], load);
        var weakest = -1;
        for (var i = 0; i < _steps.Count; i++)
        {
            if (Distance(_steps[i], step) < SameStep)
            {
                if (load >= _steps[i].Load) _steps[i] = step;
                return;
            }
            if (weakest < 0 || _steps[i].Load < _steps[weakest].Load) weakest = i;
        }
        if (_steps.Count < capacity) _steps.Add(step);
        else if (_steps[weakest].Load < load) _steps[weakest] = step;
    }

    /// <summary>Lifts all the grass at once.</summary>
    internal void Clear() => _steps.Clear();

    private static float Distance(in WorldGrassStep a, in WorldGrassStep b)
    {
        float x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
        return MathF.Sqrt(x * x + y * y + z * z);
    }
}
