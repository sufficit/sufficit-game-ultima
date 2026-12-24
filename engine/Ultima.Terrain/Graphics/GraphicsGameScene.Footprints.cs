namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Shoes are sampled 20 times a second within this distance of the player, as in the Babylon.js game.
    private const double PrintInterval = .05, PrintReach = 10;
    private GraphicsFootprints? _footprints;
    private double _printClock;

    /// <summary>Boot prints on the ground, for the measurement probe.</summary>
    internal int PrintCount => _footprints?.Visible ?? 0;

    private void AdvanceFootprints(double delta)
    {
        _footprints ??= new(Scene);
        _footprints.Advance(delta, _light[WorldLighting.Rain]);
        _printClock += delta;
        if (_printClock < PrintInterval) return;
        _printClock = 0;
        foreach (var (root, rig) in _rigs)
        {
            if (!root.Visible && !ReferenceEquals(root, _player)) continue;
            if (Math.Abs(root.Translation.X - _x) > PrintReach || Math.Abs(-root.Translation.Z - _z) > PrintReach) continue;
            for (var side = 0; side < 2; side++)
            {
                if (rig.Shoe(side) is not { } shoe) continue;
                var sole = GraphicsFootprints.Sole(shoe.WorldMatrix, rig.ShoeHalf);
                // Full rain leaves the print unchanged and skips the dust, which this scene does not draw yet.
                var print = BrowserExports.TouchDirtTrack(rig.Serial * 2 + side, sole[0], sole[1], sole[2], sole[3], sole[4],
                    Scene.Weather.Wetness, 1, 0, 0);
                if (print.Length >= 13) _footprints.Stamp(print);
            }
        }
    }
}
