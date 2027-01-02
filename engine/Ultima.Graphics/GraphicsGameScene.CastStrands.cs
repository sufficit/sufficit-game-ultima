using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine chooses and keeps the head that has the full-density groom.
    private readonly WorldHairFocus<CastMember> _castHair = new();
    private int CastStrandCount => _castHair.Head?.Skin?.StrandCount ?? 0;

    private void AdvanceCastStrands(double delta)
    {
        if (_renderer is null || _castMembers.Count == 0 && _castHair.Head is null) return;
        var eye = _renderer.Camera.Position;
        foreach (var member in _castMembers.Values)
            if (member.Skin is { } skin) _castHair.Offer(member, Vector3.DistanceSquared(eye, skin.HeadPosition));
        _castHair.Settle()?.Skin?.SetDetailedHair(false);
        if (_castHair.Head is not { Skin: { } target } closest) return;
        target.SetDetailedHair(true);
        target.AdvanceStrands(_now / 1000, delta, closest.Sheltered, _weather.Wind);
    }
}
