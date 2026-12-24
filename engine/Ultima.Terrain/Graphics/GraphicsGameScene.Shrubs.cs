using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const string ShrubAsset = "scenery.bush";
    private GraphicsShrubContact? _shrubs;
    private GraphicsScatterSet? _shrubSet;
    private Node? _shrubNode;
    private readonly List<double> _shrubActors = [];

    private void PrepareShrubs(string id, Node node, Mesh mesh)
    {
        if (id != ShrubAsset) return;
        _shrubNode = node;
        _shrubSet = _scatters[^1];
        _shrubs = new(Scene, mesh, _shrubSet);
    }

    // The ground, scattered copy or placed object under a ray. A bent shrub answers as the copy it stands for.
    private RayHit? PickGarden(Ray ray)
    {
        var hit = Scene.Raycast(ray, 400, node => _chunks.ContainsValue(node) || ScatterOf(node) is not null ||
            PlacementUid(node) is not null || _shrubs?.Draws(node) == true);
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
            if (Math.Abs(place.X - _x) > PrintReach || Math.Abs(-place.Z - _z) > PrintReach) continue;
            _shrubActors.AddRange([place.X, place.Y, place.Z]);
        }
        shrubs.Advance(delta, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_shrubActors), index => Holds(set, index));
    }
}
