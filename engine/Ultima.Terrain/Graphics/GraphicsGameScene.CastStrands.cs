using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const int StrandActorLimit = 2;
    private double _nextStrandSelection;
    private bool _castStrandsEnabled = true;
    private readonly List<(GraphicsCastSkin Skin, float Distance)> _strandCandidates = [];
    private int CastStrandCount => GraphicsCastStrands.Count * _castMembers.Values.Count(member => member.Skin?.StrandsVisible == true);

    private void UpdateCastStrands()
    {
        if (_castMembers.Count == 0 || _renderer is null || _now < _nextStrandSelection) return;
        _nextStrandSelection = _now + 250;
        _strandCandidates.Clear();
        var eye = _renderer.Camera.Position;
        foreach (var member in _castMembers.Values)
        {
            if (member.Skin is not { } skin) continue;
            var distance = Vector3.DistanceSquared(eye, skin.HeadPosition);
            // Hysteresis keeps the groom steady at the transition when the camera drifts.
            var reach = skin.StrandsVisible ? 3.1f : 2.7f;
            if (_castStrandsEnabled && distance < reach * reach) _strandCandidates.Add((skin, distance));
            else skin.SetStrandsVisible(false);
        }
        _strandCandidates.Sort(static (a, b) => a.Distance.CompareTo(b.Distance));
        for (var i = 0; i < _strandCandidates.Count; i++)
            _strandCandidates[i].Skin.SetStrandsVisible(i < StrandActorLimit);
    }
}
