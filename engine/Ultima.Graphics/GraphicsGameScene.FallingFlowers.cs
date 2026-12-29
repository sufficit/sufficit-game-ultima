using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Ipe trees shed flowers that follow part of the wind and colour the ground for a while. Only visual: every player
    // sees their own flowers, and the server keeps just the trees.
    private const int CarpetPerTree = 320;
    private const double ShedPerSecond = 2.6;
    private readonly Dictionary<string, GraphicsFallingFlowers> _fallingFlowers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _shedding = new(StringComparer.Ordinal);
    private Func<double, double, double>? _flowerFloor;

    /// <summary>Flowers in the air and on the ground, for the measurement probe.</summary>
    internal (int Falling, int Resting) FlowerCounts =>
        (_fallingFlowers.Values.Sum(flowers => flowers.Falling), _fallingFlowers.Values.Sum(flowers => flowers.Resting));

    private void AdvanceFallingFlowers(double delta)
    {
        _flowerFloor ??= FlowerFloor;
        var seconds = WorldNowMs / 1000;
        var strength = Has(GraphicsFeatures.Wind) ? _light[WorldLighting.Wind] : 0;
        foreach (var (uid, node) in _placements)
        {
            if (!node.Visible || _placementAssets.GetValueOrDefault(uid) is not { } asset || FlowerColor(asset) is not { } color) continue;
            var height = (float)WorldAssetCanon.Size(asset) * node.Scale.Y;
            if (!_fallingFlowers.TryGetValue(asset, out var flowers))
                _fallingFlowers[asset] = flowers = new(Scene, "fallen-" + asset, color, 1600);
            if (!_shedding.TryGetValue(uid, out var due))
                flowers.Carpet(node.Translation, height, CarpetPerTree, seconds, strength, _flowerFloor);
            var wind = WorldWind.At(node.Translation.X, -node.Translation.Z, seconds, strength);
            // Stronger wind takes more flowers.
            due += delta * ShedPerSecond * Math.Min(3, .6 + double.Hypot(wind.East, wind.North) * .25);
            for (; due >= 1; due--) flowers.Shed(node.Translation, height);
            _shedding[uid] = due;
        }
        foreach (var flowers in _fallingFlowers.Values) flowers.Advance((float)delta, seconds, strength, _flowerFloor);
    }

    // The same colours as the trees' own flowers (scripts/build-fruit-trees.mjs).
    private static Vector3? FlowerColor(string asset) => asset switch
    {
        "flora.ipe-yellow" => new(.95f, .56f, .015f),
        "flora.ipe-pink" => new(.80f, .17f, .42f),
        _ => null,
    };

    // Flowers float on the ponds; elsewhere they lie on the ground.
    private double FlowerFloor(double x, double z)
    {
        var floor = GroundHeight(x, z);
        foreach (var (node, op) in _waterOps)
            if (double.Hypot(x - op.X, z - op.Z) < op.R) floor = Math.Max(floor, node.Translation.Y);
        return floor;
    }
}
