using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const string ShrubAsset = "scenery.bush";
    // The shrub's own colour atlas with the leaf veins of game-shrub-material.js drawn in once, so they cost no shader work.
    private const string ShrubVeins = "assets/foliage/bilberry-veins.webp";
    private const string ShrubVeinsHash = "455559871dd3ce57bbba3779ff68f581ad76432911d9f4a125656c68f2b228cd";
    private GraphicsShrubContact? _shrubs;
    private GraphicsScatterSet? _shrubSet;
    private Node? _shrubNode;
    private readonly List<double> _shrubActors = [];

    // Share of its own colour a shrub keeps in the shade, as the PBR shrub of game-canopy.js.
    private const float ShrubFill = .14f;

    // Without the veined atlas the shrub keeps the texture of its model.
    private async Task DressShrubAsync(Scene source)
    {
        var bytes = await VerifiedBytesAsync(ShrubVeins, ShrubVeinsHash);
        var image = bytes is null ? null : new Image { Name = "bilberry-veins", MimeType = "image/webp", Data = bytes };
        var materials = source.Traverse().SelectMany(node => node.Mesh?.Primitives ?? [])
            .Select(primitive => primitive.Material).OfType<Material>().Distinct();
        foreach (var material in materials)
        {
            if (material.BaseColorTexture is not { } atlas) continue;
            if (image is not null)
                material.BaseColorTexture = atlas = new TextureReference
                {
                    Texture = new Texture { Name = image.Name, Image = image, Sampler = atlas.Texture.Sampler },
                    TexCoord = atlas.TexCoord, Transform = atlas.Transform,
                };
            // The fill follows the atlas, so leaves and stems keep their separate colours.
            material.EmissiveTexture = atlas;
            material.EmissiveFactor = new(ShrubFill);
        }
    }

    private void PrepareShrubs(string id, Node node, Mesh mesh)
    {
        if (id != ShrubAsset) return;
        _shrubNode = node;
        _shrubSet = _garden.Scatters.All[^1];
        _shrubs = new(Scene, mesh, _shrubSet);
    }

    // The ground, scattered copy or placed object under a ray. A bent shrub answers as the copy it stands for.
    private RayHit? PickGarden(Ray ray, bool water = false)
    {
        var hit = Scene.Raycast(ray, 400, node => _chunks.ContainsValue(node) || ScatterOf(node) is not null ||
            PlacementUid(node) is not null || _shrubs?.Draws(node) == true || water && _waterNodes.ContainsKey(node));
        return hit is not null && _shrubNode is { } scatter && _shrubs is { } shrubs && shrubs.Draws(hit.Node)
            ? hit with { Node = scatter, Instance = shrubs.CopyAt(hit.Instance) } : hit;
    }

    private void ClearStepEffects()
    {
        _dust?.Clear();
        _grassPress?.Clear();
        _shrubs?.Clear();
    }

    private void AdvanceShrubs(double delta)
    {
        if (_shrubs is not { } shrubs || _shrubSet is not { } set) return;
        _shrubActors.Clear();
        foreach (var root in _rigs.Keys)
        {
            // The player's own body still touches shrubs while the first-person view hides it.
            if (!root.Visible && !ReferenceEquals(root, _player)) continue;
            var place = root.Translation;
            if (Math.Abs(place.X - _sim.X) > PrintReach || Math.Abs(-place.Z - _sim.Z) > PrintReach) continue;
            _shrubActors.AddRange([place.X, place.Y, place.Z]);
        }
        shrubs.Advance(delta, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_shrubActors), index => Holds(set, index));
    }
}
