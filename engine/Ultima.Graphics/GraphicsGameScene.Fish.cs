using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Placed koi: the engine tells where each one swims (WorldKoiSwim) and the scene moves its node.
    private readonly Dictionary<Node, Vector3> _fishHomes = [];

    private void SwimFish()
    {
        var swimming = 0;
        foreach (var (uid, node) in _placements)
        {
            if (_garden.Placed.Asset(uid) != WorldKoiSwim.Asset) continue;
            swimming++;
            if (!_fishHomes.TryGetValue(node, out var home)) _fishHomes[node] = home = node.Translation;
            var swim = WorldKoiSwim.At(home.X, -home.Z, _now);
            node.Translation = home + ToGraphics(swim.X, swim.Y, swim.Z);
            // Mirroring Z for the renderer reverses the turn.
            node.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-swim.Turn);
        }
        if (_fishHomes.Count == swimming) return;
        var drawn = _placements.Values.ToHashSet();
        foreach (var node in _fishHomes.Keys.Where(node => !drawn.Contains(node)).ToArray()) _fishHomes.Remove(node);
    }
}
