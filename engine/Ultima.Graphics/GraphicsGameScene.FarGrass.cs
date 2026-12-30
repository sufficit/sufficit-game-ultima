using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

// The far ring of grass: large tiles of single blades that grow where the near grass shrinks, up to the horizon range.
internal sealed partial class GraphicsGameScene
{
    private readonly Dictionary<(int X, int Z), Node?> _farGrass = [];
    private readonly Material _farGrassMaterial = new()
    {
        Name = "garden-grass-distant", BaseColorFactor = new(WorldGrassBlade.Tint, 1), EmissiveFactor = WorldGrassBlade.Glow,
        MetallicFactor = 0, RoughnessFactor = WorldGrassBlade.FarRoughness, DoubleSided = true,
    };

    /// <summary>Far grass tiles that hold blades, for the measurement probe.</summary>
    internal int FarGrassCount => _farGrass.Values.Count(node => node is not null);

    private void StreamFarGrass(double[] quality)
    {
        double near = quality[0], range = quality[1];
        _farGrassMaterial.GroundCoverStart = (float)near;
        _farGrassMaterial.GroundCoverRange = (float)range;
        var ring = FarRing;
        var next = ring.NearestMissing(_farGrass, _sim.X, _sim.Z);
        foreach (var (key, node) in _farGrass)
        {
            if (ring.Left(key, _sim.X, _sim.Z)) RemoveGroundCover(_farGrass, key);
            else if (node is not null) node.Visible = ring.ShowsFar(key, _sim.X, _sim.Z, near, range);
        }
        if (next is not { } tile) return;
        var samples = _world.Ground.Palette.BuildGrassTile(tile.X, tile.Z, (int)quality[3], WorldBounds.Half, ring.Size);
        if (samples.Length == 0)
        {
            _farGrass[tile] = null;
            return;
        }
        var added = Scene.Add(GraphicsGrassTile.BuildFar($"grass-distant:{tile.X}:{tile.Z}", samples, _farGrassMaterial, GrassGround));
        added.Visible = ring.ShowsFar(tile, _sim.X, _sim.Z, near, range);
        _farGrass[tile] = added;
    }
}
