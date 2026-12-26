namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>How the held load would move from the present grip (WorldDragSession.Gauge), or empty when none is held.</summary>
    internal double[] PushGauge()
    {
        if (_held is not { Drag: { } drag }) return [];
        var gauge = _playerSession.Drag.Gauge(drag, _sim.X, _sim.Z);
        _dragFeel.Write(gauge, Has(GraphicsFeatures.ImpactEffects));
        return gauge;
    }
}
