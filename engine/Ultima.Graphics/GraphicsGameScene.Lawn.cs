using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private readonly Dictionary<(int X, int Z), Node?> _lawn = [];
    private TerrainLawnTemplate? _lawnSource;
    private Material? _lawnMaterial;

    private int LawnCount => _lawn.Values.Count(node => node is not null);

    // Use the same verified catalog strip and atlas as the Babylon garden. Procedural
    // grass provides coverage while the strip loads or if the asset is unavailable.
    private async Task LoadLawnAsync()
    {
        var source = await AssetAsync("flora.lawn-strip");
        var primitive = source?.Nodes.SelectMany(node => node.Traverse())
            .SelectMany(node => node.Mesh?.Primitives ?? []).FirstOrDefault();
        if (primitive is null || primitive.TexCoords.Count == 0 ||
            primitive.Material?.BaseColorTexture is not { } atlas) return;

        _lawnSource = GraphicsGrassTile.PrepareLawn(primitive, primitive.TexCoords[0]);
        _lawnMaterial = new Material
        {
            Name = "garden-lawn", BaseColorTexture = atlas, BaseColorFactor = new(WorldGrassBlade.LawnTint, 1),
            EmissiveFactor = WorldGrassBlade.LawnGlow, MetallicFactor = 0, RoughnessFactor = WorldGrassBlade.LawnRoughness,
            DoubleSided = true, AlphaMode = AlphaMode.Mask, AlphaCutoff = primitive.Material.AlphaCutoff,
            PressResponse = WorldGrassBlade.PressResponse, GroundCoverDepth = .12f,
        };
    }
}
