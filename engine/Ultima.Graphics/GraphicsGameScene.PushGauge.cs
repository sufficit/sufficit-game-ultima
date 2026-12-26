namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>How the held load would move from the present grip (WorldDragSession.Gauge), or empty when none is held.</summary>
    internal double[] PushGauge() =>
        _held is { Drag: { } drag } ? _playerSession.Drag.Gauge(drag, _sim.X, _sim.Z) : [];
}
