using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

// The far ring of grass: large tiles of single blades that grow where the near grass shrinks, up to the horizon range.
internal sealed partial class GraphicsGameScene
{
    private const int FarGrassTile = 24;
    private readonly Dictionary<(int X, int Z), Node?> _farGrass = [];
    private readonly Material _farGrassMaterial = new()
    {
        Name = "garden-grass-distant", BaseColorFactor = new(.86f, .93f, .82f, 1), EmissiveFactor = new(.06f, .10f, .03f),
        MetallicFactor = 0, RoughnessFactor = 1, DoubleSided = true,
    };

    /// <summary>Far grass tiles that hold blades, for the measurement probe.</summary>
    internal int FarGrassCount => _farGrass.Values.Count(node => node is not null);

    private void StreamFarGrass(double[] quality)
    {
        double near = quality[0], range = quality[1];
        _farGrassMaterial.GroundCoverStart = (float)near;
        _farGrassMaterial.GroundCoverRange = (float)range;
        var reach = range + FarGrassTile * Math.Sqrt(.5);
        (int X, int Z)? next = null;
        var nearest = double.MaxValue;
        for (var z = (int)Math.Floor((_sim.Z - reach) / FarGrassTile); z <= (int)Math.Floor((_sim.Z + reach) / FarGrassTile); z++)
        for (var x = (int)Math.Floor((_sim.X - reach) / FarGrassTile); x <= (int)Math.Floor((_sim.X + reach) / FarGrassTile); x++)
        {
            var distance = FarGrassDistance((x, z));
            if (distance > reach || distance >= nearest || _farGrass.ContainsKey((x, z))) continue;
            (next, nearest) = ((x, z), distance);
        }
        foreach (var (key, node) in _farGrass.ToArray())
        {
            if (FarGrassDistance(key) > reach + 6) RemoveGroundCover(_farGrass, key);
            else if (node is not null) node.Visible = FarGrassShows(key, near * .64, range);
        }
        if (next is not { } tile) return;
        var samples = _world.Ground.Palette.BuildGrassTile(tile.X, tile.Z, (int)quality[3], WorldHalf, FarGrassTile);
        if (samples.Length == 0)
        {
            _farGrass[tile] = null;
            return;
        }
        var added = Scene.Add(GraphicsGrassTile.BuildFar($"grass-distant:{tile.X}:{tile.Z}", samples, _farGrassMaterial, GrassGround));
        added.Visible = FarGrassShows(tile, near * .64, range);
        _farGrass[tile] = added;
    }

    private double FarGrassDistance((int X, int Z) tile) =>
        double.Hypot((tile.X + .5) * FarGrassTile - _sim.X, (tile.Z + .5) * FarGrassTile - _sim.Z);

    // Skip tiles whose blades all have zero height: wholly inside the near grass or wholly past the horizon.
    private bool FarGrassShows((int X, int Z) tile, double inner, double range)
    {
        const double half = FarGrassTile / 2.0;
        double x = Math.Abs((tile.X + .5) * FarGrassTile - _sim.X), z = Math.Abs((tile.Z + .5) * FarGrassTile - _sim.Z);
        return double.Hypot(Math.Max(0, x - half), Math.Max(0, z - half)) < range && double.Hypot(x + half, z + half) > inner;
    }
}
