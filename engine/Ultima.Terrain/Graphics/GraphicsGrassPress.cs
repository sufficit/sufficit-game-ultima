using System.Numerics;
using Sufficit.Graphics.Effects;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Shoes flattening the grass: the recent contacts, handed to the renderer as ground presses. The support and recovery
/// rules are those of <c>GrassFootprints</c>, with one press per step instead of a pressure grid.
/// </summary>
internal sealed class GraphicsGrassPress(List<GroundPress> presses)
{
    internal const float Response = .88f;
    // A planted shoe refreshes its press instead of adding one for every sample.
    private const float SameStep = .12f;

    /// <summary>Lets the grass rise again: 1.6 s when dry, up to 6 s when soaked.</summary>
    internal void Advance(double elapsed, double wetness)
    {
        var recovery = (float)(Math.Max(0, elapsed) / (1.6 + 4.4 * Math.Clamp(wetness, 0, 1)));
        for (var i = presses.Count - 1; i >= 0; i--)
        {
            var load = presses[i].Load - recovery;
            if (load <= 0) presses.RemoveAt(i);
            else presses[i] = presses[i] with { Load = load };
        }
    }

    /// <summary>Presses under a sole [x, y, z, east, north] in engine coordinates, when it stands on the ground.</summary>
    internal void Touch(ReadOnlySpan<double> sole, double ground)
    {
        var gap = sole[1] - ground;
        if (!(gap is >= -.09 and <= .075)) return;
        var load = (float)(1 - Math.Clamp((gap - .035) / .04, 0, 1));
        if (load <= 0) return;
        // The engine's +Z is -Z in the renderer.
        var press = new GroundPress(new((float)sole[0], (float)ground, -(float)sole[2]), (float)Math.Atan2(sole[3], -sole[4]), load);
        var weakest = -1;
        for (var i = 0; i < presses.Count; i++)
        {
            if (Vector3.Distance(presses[i].Position, press.Position) < SameStep)
            {
                if (load >= presses[i].Load) presses[i] = press;
                return;
            }
            if (weakest < 0 || presses[i].Load < presses[weakest].Load) weakest = i;
        }
        if (presses.Count < GroundPress.Max) presses.Add(press);
        else if (presses[weakest].Load < load) presses[weakest] = press;
    }

    internal void Clear() => presses.Clear();
}
