using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Effects of the pushed load: dust at its trailing edge, a burst and a camera shake when it hits something.
    // The engine decides when (WorldDragFeel) and how the view shakes (CameraShake); nothing here moves a body.
    private const int BurstPuffs = 8;
    // Share of the camera distance the view moves at full trauma: about 16 pixels on a 700 pixel high scene.
    private const double ShakeReach = .02;
    private readonly WorldDragFeel _dragFeel = new();
    private readonly CameraShake _shake = new();
    private readonly double[] _dragPuffs = new double[BurstPuffs * 6];
    private double _dragX, _dragZ;
    private bool _feltDrag;

    private void FeelDrag(double delta)
    {
        if (_held is not { Drag: { } drag })
        {
            _feltDrag = false;
            return;
        }
        if (!_feltDrag)
        {
            _dragFeel.Reset();
            (_feltDrag, _dragX, _dragZ) = (true, drag.X, drag.Z);
        }
        var travel = new WorldDrag.Point(drag.X - _dragX, drag.Z - _dragZ);
        (_dragX, _dragZ) = (drag.X, drag.Z);
        var hits = _dragFeel.Hits;
        var trauma = _dragFeel.Advance(delta, drag.Pulled ? drag.Step[3] : 0, _playerSession.Drag.Impact[0] != 0);
        if (Has(GraphicsFeatures.ImpactEffects)) _shake.Add(trauma);
        if (_dust is null || !Has(GraphicsFeatures.Footprints)) return;
        if (_dragFeel.Hits > hits)
            RaiseDragDust(drag, new(drag.X - _sim.X, drag.Z - _sim.Z), BurstPuffs, -1);
        else if (_dragFeel.RaisesDust(delta)) RaiseDragDust(drag, travel, 2, 1);
    }

    // side 1 raises it behind the travel, -1 ahead of it. Rain and wet ground hold the dust; grass lets less through.
    private void RaiseDragDust(PlayerDrag drag, WorldDrag.Point direction, int count, int side)
    {
        var dry = 1 - Math.Max(_light[WorldLighting.Rain], Scene.Weather.Wetness);
        if (dry < .32 || _dustIntensity <= 0) return;
        var wind = WorldWind.At(drag.X, drag.Z, WorldNowMs / 1000, _light[WorldLighting.Wind]);
        var filled = 0;
        for (var i = 0; i < count; i++)
        {
            var edge = WorldDragFeel.Edge(drag, Random.Shared.NextDouble(), direction * side);
            double x = drag.X + edge.X, z = drag.Z + edge.Z, y = _world.Ground.VisibleHeight(x, z, true, double.NaN, 0);
            if (Random.Shared.NextDouble() > dry * Math.Max(.4, _world.Ground.Palette.DirtCoverage(x, y, z))) continue;
            var length = Math.Max(.05, double.Hypot(edge.X, edge.Z));
            var burst = side < 0 ? .7 : .25;
            _dragPuffs[filled++] = x;
            _dragPuffs[filled++] = y + .05;
            _dragPuffs[filled++] = z;
            _dragPuffs[filled++] = wind.East * .44 + edge.X / length * burst;
            _dragPuffs[filled++] = side < 0 ? .42 : .22;
            _dragPuffs[filled++] = wind.North * .44 + edge.Z / length * burst;
        }
        _dust!.Kick(_dragPuffs.AsSpan(0, filled));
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
