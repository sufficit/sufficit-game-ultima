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
        // Keep the full-density groom for the closest head. The outer radius avoids rebuilding at the boundary.
        foreach (var member in _castMembers.Values)
        {
            if (!_castStrandsEnabled || member.Skin is not { } skin) continue;
            var distance = Vector3.DistanceSquared(eye, skin.HeadPosition);
            var retained = ReferenceEquals(member, _detailedCast);
            var radius = retained ? 3.1f : 2.7f;
            var score = retained ? distance * .90f : distance;
            if (distance >= radius * radius || score >= best) continue;
            (closest, best) = (member, score);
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
