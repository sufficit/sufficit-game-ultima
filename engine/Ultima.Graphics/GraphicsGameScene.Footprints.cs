using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private GraphicsFootprints? _footprints;
    private GraphicsStepDust? _dust;
    private GraphicsGrassPress? _grassPress;
    private readonly WorldStepClock _stepClock = new();

    /// <summary>Boot prints on the ground, for the measurement probe.</summary>
    internal int PrintCount => _footprints?.Visible ?? 0;

    private bool StepsFollowed(Node root) => WorldFootprints.Follows(root.Visible, ReferenceEquals(root, _player),
        root.Translation.X, -root.Translation.Z, _sim.X, _sim.Z);

    private void AdvanceFootprints(double delta)
    {
        _footprints ??= new(Scene);
        _dust ??= NewDust();
        var rain = _light[WorldLighting.Rain];
        _footprints.Advance(delta, rain);
        if (_renderer is { } renderer) _dust.Advance(delta, renderer.Camera.Alpha, renderer.Camera.Beta);
        var sampled = _stepClock.Advance(delta);
        if (sampled <= 0) return;
        // The renderer redraws grass shadows when a press changes, so presses move at the sampling rate, not every frame.
        _grassPress ??= new(Scene.Presses);
        _grassPress.Advance(sampled, Scene.Weather.Wetness);
        var seconds = WorldNowMs / 1000;
        foreach (var (root, rig) in _rigs)
        {
            if (!StepsFollowed(root)) continue;
            for (var side = 0; side < 2; side++)
            {
                if (rig.Shoe(side) is not { } shoe) continue;
                var sole = WorldFootprintPose.Sole(shoe.WorldMatrix, rig.ShoeHalf);
                _grassPress.Touch(sole, GrassGround(sole[0], sole[2]));
                var print = _world.TouchTrack(rig.Serial * 2 + side, sole[0], sole[1], sole[2], sole[3], sole[4],
                    Scene.Weather.Wetness, rain, seconds, _light[WorldLighting.Wind]);
                if (print.Length < 14) continue;
                _footprints.Stamp(print);
                // The dust count, then six values per particle.
                _dust.Kick(print.AsSpan(14));
            }
        }
        _grassPress.Show();
    }
}
