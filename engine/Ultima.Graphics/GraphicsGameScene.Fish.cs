using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Placed koi swim in slow circles around the point where they were placed. The movement is only visual: every
    // player sees their own phase, and the server keeps the placement's position.
    private const string FishAsset = "fauna.koi";
    private const double FishCircle = .75, FishSpeed = .35;
    private readonly Dictionary<Node, Vector3> _fishHomes = [];

    private void SwimFish()
    {
        var swimming = 0;
        foreach (var (uid, node) in _placements)
        {
            if (_placementAssets.GetValueOrDefault(uid) != FishAsset) continue;
            swimming++;
            if (!_fishHomes.TryGetValue(node, out var home)) _fishHomes[node] = home = node.Translation;
            // Each home gives its own phase and pace, so a shoal does not move as one.
            var pace = 1 + .3 * Math.Sin(home.X * 5 + home.Z * 3);
            var angle = _now / 1000 * FishSpeed / FishCircle * pace + home.X * 2 + home.Z;
            var (sin, cos) = Math.SinCos(angle);
            node.Translation = home + new Vector3((float)(cos * FishCircle), (float)(Math.Sin(angle * 1.7) * .04), (float)(sin * FishCircle));
            // The drawn model faces local -X (see Place), turned here along the circle, with a slight wag.
            node.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)(Math.Atan2(cos, sin) + .12 * Math.Sin(_now / 180 + home.X)));
        }
        if (_fishHomes.Count == swimming) return;
        var drawn = _placements.Values.ToHashSet();
        foreach (var node in _fishHomes.Keys.Where(node => !drawn.Contains(node)).ToArray()) _fishHomes.Remove(node);
    }
}
