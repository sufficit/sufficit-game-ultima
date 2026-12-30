using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCastSkin
{
    private readonly List<(Mesh Mesh, MeshPrimitive Primitive)> _hairCards = [];
    private GraphicsCastStrands? _strands;
    private Vector3? _lastHairPosition;
    internal Vector3 HeadPosition => _head.WorldPosition;
    internal int StrandCount => _strands?.Built ?? 0;
    internal float StrandMotion => _strands?.Motion ?? 0;

    internal void SetDetailedHair(bool enabled)
    {
        if (!enabled)
        {
            if (_strands is null) return;
            _head.RemoveChild(_strands.Node);
            _strands = null;
            _lastHairPosition = null;
            foreach (var (mesh, card) in _hairCards)
                if (!mesh.Primitives.Contains(card)) mesh.Primitives.Add(card);
        }
        else if (_strands is null && _hairCards.Count > 0 && _style is { } style)
        {
            var scalp = _meshes.SelectMany(item => item.Original.Primitives)
                .FirstOrDefault(part => part.Material?.Name == "avatar-skin");
            if (scalp is null) return;
            var color = WorldColour.Hair(style.HairColor ?? _colors[4], style.HairColor is not null);
            _strands = GraphicsCastStrands.Create(scalp, style, _identity, color, _bindToHead);
            if (_strands is null) return;
            _head.AddChild(_strands.Node);
            foreach (var (mesh, card) in _hairCards) mesh.Primitives.Remove(card);
        }
    }

    internal void AdvanceStrands(double time, double delta, bool sheltered, double strength)
    {
        if (_strands is null) return;
        _strands.Grow();
        var position = _actor.Translation;
        var wind = WorldWind.At(position.X, -position.Z, time, strength);
        var exposure = sheltered ? .045f : .15f;
        var gust = new Vector3((float)wind.East, 0, (float)-wind.North) * exposure;
        if (_lastHairPosition is { } last && delta > 0) gust -= (position - last) * (.33f / (float)delta);
        _lastHairPosition = position;
        _strands.Animate(time, delta, gust, HairWetness);
    }
}
