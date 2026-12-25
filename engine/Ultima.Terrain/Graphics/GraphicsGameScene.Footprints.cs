namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Shoes are sampled 20 times a second within this distance of the player, as in the Babylon.js game.
    private const double PrintInterval = .05, PrintReach = 10;
    private GraphicsFootprints? _footprints;
    private GraphicsStepDust? _dust;
    private GraphicsGrassPress? _grassPress;
    private double _printClock;

    /// <summary>Boot prints on the ground, for the measurement probe.</summary>
    internal int PrintCount => _footprints?.Visible ?? 0;

    private void AdvanceFootprints(double delta)
    {
        _footprints ??= new(Scene);
        _dust ??= NewDust();
        var rain = _light[WorldLighting.Rain];
        _footprints.Advance(delta, rain);
        if (_renderer is { } renderer) _dust.Advance(delta, renderer.Camera.Alpha, renderer.Camera.Beta);
        _printClock += delta;
        if (_printClock < PrintInterval) return;
        // The renderer redraws grass shadows when a press changes, so presses move at the sampling rate, not every frame.
        _grassPress ??= new(Scene.Presses);
        _grassPress.Advance(_printClock, Scene.Weather.Wetness);
        _printClock = 0;
        var seconds = WorldNowMs / 1000;
        foreach (var (root, rig) in _rigs)
        {
            if (!root.Visible && !ReferenceEquals(root, _player)) continue;
            if (Math.Abs(root.Translation.X - _sim.X) > PrintReach || Math.Abs(-root.Translation.Z - _sim.Z) > PrintReach) continue;
            for (var side = 0; side < 2; side++)
            {
                if (rig.Shoe(side) is not { } shoe) continue;
                var sole = GraphicsFootprints.Sole(shoe.WorldMatrix, rig.ShoeHalf);
                _grassPress.Touch(sole, GrassGround(sole[0], sole[2]));
                var print = BrowserExports.TouchDirtTrack(rig.Serial * 2 + side, sole[0], sole[1], sole[2], sole[3], sole[4],
                    Scene.Weather.Wetness, rain, seconds, _light[WorldLighting.Wind]);
                if (print.Length < 14) continue;
                _footprints.Stamp(print);
                // The dust count, then six values per particle.
                _dust.Kick(print.AsSpan(14));
            }
        }
    }
}
