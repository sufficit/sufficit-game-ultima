using Sufficit.Graphics.Effects;

namespace Ultima.Terrain.Graphics;

/// <summary>Hands the engine's steps on the grass (WorldGrassPress) to the renderer as ground presses.</summary>
internal sealed class GraphicsGrassPress(List<GroundPress> presses)
{
    internal const float Response = .88f;
    private readonly WorldGrassPress _grass = new(GroundPress.Max);

    internal void Advance(double elapsed, double wetness) => _grass.Advance(elapsed, wetness);

    internal void Touch(ReadOnlySpan<double> sole, double ground) => _grass.Touch(sole, ground);

    /// <summary>Gives the renderer the steps as they stand now; call it after the soles of a sample.</summary>
    internal void Show()
    {
        presses.Clear();
        // The engine's +Z is -Z in the renderer.
        for (var i = 0; i < _grass.Steps.Count; i++)
        {
            var step = _grass.Steps[i];
            presses.Add(new(new(step.X, step.Y, -step.Z), (float)Math.Atan2(step.East, -step.North), step.Load));
        }
    }

    internal void Clear()
    {
        _grass.Clear();
        presses.Clear();
    }
}
