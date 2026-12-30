using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private CastMember? _detailedCast;
    private bool _castStrandsEnabled = true;
    private int CastStrandCount => _detailedCast?.Skin?.StrandCount ?? 0;

    private void AdvanceCastStrands(double delta)
    {
        if (_renderer is null || _castMembers.Count == 0 && _detailedCast is null) return;
        var eye = _renderer.Camera.Position;
        CastMember? closest = null;
        var best = float.PositiveInfinity;
        // The engine chooses the head that keeps the full-density groom.
        foreach (var member in _castMembers.Values)
        {
            if (!_castStrandsEnabled || member.Skin is not { } skin) continue;
            if (WorldHairDetail.Prefers(Vector3.DistanceSquared(eye, skin.HeadPosition), ReferenceEquals(member, _detailedCast), ref best))
                closest = member;
        }
        if (!ReferenceEquals(closest, _detailedCast))
        {
            _detailedCast?.Skin?.SetDetailedHair(false);
            _detailedCast = closest;
        }
        if (closest?.Skin is not { } target) return;
        target.SetDetailedHair(true);
        target.AdvanceStrands(_now / 1000, delta, closest.Sheltered, WorldWeather.Find(_weatherMode).Wind);
    }
}
