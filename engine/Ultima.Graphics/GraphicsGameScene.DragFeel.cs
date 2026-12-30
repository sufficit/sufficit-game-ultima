using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Effects of the pushed load: dust at its trailing edge, a burst and a camera shake when it hits something.
    // The engine decides when (WorldDragFeel), which dust rises (WorldDragDust) and how the view
    // shakes (CameraShake); nothing here moves a body.
    // Share of the camera distance the view moves at full trauma: about 16 pixels on a 700 pixel high scene.
    private const double ShakeReach = .02;
    private readonly WorldDragFeel _dragFeel = new();
    private readonly CameraShake _shake = new();
    private readonly WorldDragDust _dragDust = new();

    private void FeelDrag(double delta)
    {
        var drag = _held?.Drag;
        var effect = _dragFeel.Follow(drag, _sim.X, _sim.Z, delta, _playerSession.Drag.Impact[0] != 0,
            _dust is not null && Has(GraphicsFeatures.Footprints));
        if (Has(GraphicsFeatures.ImpactEffects)) _shake.Add(effect.Trauma);
        if (drag is not null && effect.Dust) RaiseDragDust(drag, effect.Direction, effect.Burst);
    }

    private void RaiseDragDust(PlayerDrag drag, WorldDrag.Point direction, bool burst)
    {
        if (_dustIntensity <= 0) return;
        var ground = _world.Ground;
        _dust!.Kick(_dragDust.Raise(drag, direction, burst, 1 - Math.Max(_light[WorldLighting.Rain], Scene.Weather.Wetness),
            WorldWind.At(drag.X, drag.Z, WorldNowMs / 1000, _light[WorldLighting.Wind]),
            (x, z) => ground.VisibleHeight(x, z, true, double.NaN, 0), (x, y, z) => ground.Palette.DirtCoverage(x, y, z)));
    }

    // The view's offset this frame, in renderer coordinates; zero at rest.
    private Vector3 ShakeCamera(Sufficit.Graphics.WebGpu.OrbitCamera camera, double delta)
    {
        if (!Has(GraphicsFeatures.ImpactEffects)) _shake.Rest();
        _shake.Advance(delta);
        if (_shake.Trauma <= 0) return Vector3.Zero;
        var reach = ShakeReach * Math.Clamp(_camera.Distance, 1, 12);
        var right = new Vector3(MathF.Sin(camera.Alpha), 0, -MathF.Cos(camera.Alpha));
        return right * (float)(_shake.Right * reach) + Vector3.UnitY * (float)(_shake.Up * reach * .7);
    }
}
