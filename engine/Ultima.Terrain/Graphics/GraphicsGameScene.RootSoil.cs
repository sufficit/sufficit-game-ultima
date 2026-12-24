using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The earth of an uprooted plant: the clod that travels with it and the bare soil it left, which the grass takes
    // back over weeks of world time (WorldAssetPhysics.BarePatchRadius).
    private const double DayMs = 86400000;
    private static readonly Material RootSoil = new()
    {
        Name = "garden-root-soil", BaseColorFactor = new(.133f, .060f, .025f, 1), MetallicFactor = 0, RoughnessFactor = .96f,
    };

    private sealed record Hollow(double X, double Y, double Z, double Radius, double SinceMs, Node Node);

    private readonly Dictionary<string, Hollow> _hollows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Node> _rootBalls = new(StringComparer.Ordinal);
    private Mesh? _clod;

    private double WorldNowMs => double.IsFinite(_epochAnchor) ? WorldEpochMs + _now - _epochAnchor : WorldEpochMs;

    private Node Clod(string name) =>
        Scene.Add(new Node(name) { Mesh = _clod ??= MeshBuilder.ToMesh("garden-root-soil", MeshBuilder.Sphere(1, 14, 8, RootSoil)) });

    private void Uproot(CarryItem item, Vector3 place)
    {
        if (item.Root is not { } root) return;
        Bare(item.Id, Math.Round(place.X, 3), Math.Round(place.Y + item.Bottom + .012, 3), Math.Round(-place.Z, 3), root.Radius * 1.25, WorldNowMs);
    }

    private void Bare(string id, double x, double y, double z, double radius, double sinceMs)
    {
        if (_hollows.Remove(id, out var old)) Scene.Nodes.Remove(old.Node);
        var node = Clod("garden-root-hollow");
        node.Translation = ToGraphics(x, y, z);
        _hollows[id] = new(x, y, z, radius, sinceMs, node);
        Regrow(_hollows[id]);
    }

    private void Regrow(Hollow hollow)
    {
        var bare = (float)WorldAssetPhysics.BarePatchRadius(hollow.Radius, (WorldNowMs - hollow.SinceMs) / DayMs);
        hollow.Node.Visible = bare > 0;
        if (bare > 0) hollow.Node.Scale = new(bare, .006f, bare);
    }

    // The bare soil a shared record keeps; its time is in seconds.
    private void ReadHollow(string id, JsonElement edit)
    {
        if (!edit.TryGetProperty("hollow", out var hollow) || hollow.ValueKind != JsonValueKind.Object) return;
        double x = Number(hollow, "x"), y = Number(hollow, "y"), z = Number(hollow, "z"), radius = Number(hollow, "r"), at = Number(hollow, "at") * 1000;
        if (!double.IsFinite(x + y + z + radius + at) || _hollows.TryGetValue(id, out var known) && known.SinceMs == at) return;
        Bare(id, x, y, z, radius, at);
    }

    private void Replant(string id)
    {
        if (_hollows.Remove(id, out var hollow)) Scene.Nodes.Remove(hollow.Node);
        if (_rootBalls.Remove(id, out var ball)) Scene.Nodes.Remove(ball);
    }

    // Moved plants show their clod as soon as their model is here; runs when the drawn set changes.
    private void SyncRootSoil()
    {
        foreach (var hollow in _hollows.Values) Regrow(hollow);
        foreach (var id in _relocations.Keys)
        {
            foreach (var set in _scatters)
            {
                var index = set.IndexOf(id);
                if (index < 0) continue;
                if (CarryItemOf(set, index) is { } item) FollowRootBall(item);
                break;
            }
        }
    }

    private void FollowRootBall(CarryItem item)
    {
        if (item.Root is not { } root || !item.Set.IsMoved(item.Index)) return;
        if (!_rootBalls.TryGetValue(item.Id, out var ball))
        {
            _rootBalls[item.Id] = ball = Clod("garden-root-ball");
            ball.Scale = new((float)root.Radius, (float)root.Depth, (float)root.Radius);
        }
        ball.Translation = item.Set.Current.Translation(item.Index) + new Vector3(0, (float)(item.Bottom - root.Depth * .45), 0);
        ball.Visible = item.Set.Current.IsVisible(item.Index);
    }
}
