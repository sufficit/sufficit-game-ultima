namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The flowers trees shed: the engine chooses the trees and moves the flowers (WorldTreeFlowers), the scene draws them.
    private readonly WorldTreeFlowers _treeFlowers = new();
    private readonly List<GraphicsFallingFlowers> _fallingFlowers = [];
    private Func<double, double, double>? _flowerFloor;

    /// <summary>Flowers in the air and on the ground, for the measurement probe.</summary>
    internal (int Falling, int Resting) FlowerCounts => _treeFlowers.Counts;

    private void AdvanceFallingFlowers(double delta)
    {
        _treeFlowers.Advance(_garden.Placed, delta, WorldNowMs / 1000, Has(GraphicsFeatures.Wind) ? _light[WorldLighting.Wind] : 0,
            _flowerFloor ??= FlowerFloor);
        for (var i = 0; i < _treeFlowers.Kinds.Count; i++)
        {
            if (i == _fallingFlowers.Count)
            {
                var kind = _treeFlowers.Kinds[i];
                _fallingFlowers.Add(new(Scene, "fallen-" + kind.Asset, kind.Color, kind.Flowers));
            }
            _fallingFlowers[i].Draw();
        }
    }

    // Flowers float on the ponds; elsewhere they lie on the ground.
    private double FlowerFloor(double x, double z) => _waters.Float(x, z, GroundHeight(x, z));
}
