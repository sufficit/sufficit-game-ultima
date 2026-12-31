using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The flowers the trees on the map shed: which trees do, in which colour and how often. Only visual: every player sees
/// their own flowers, and the server keeps just the trees.
/// </summary>
internal sealed class WorldTreeFlowers(Random? random = null)
{
    /// <summary>Flowers kept for each kind of tree.</summary>
    internal const int PerKind = 1600;

    private readonly List<Kind> _kinds = [];
    private readonly Dictionary<string, double> _due = new(StringComparer.Ordinal);

    /// <summary>One kind of tree seen so far, and its flowers.</summary>
    internal sealed record Kind(string Asset, Vector3 Color, WorldFallingFlowers Flowers);

    /// <summary>The kinds seen so far, in order; a view draws each one and new ones come last.</summary>
    internal IReadOnlyList<Kind> Kinds => _kinds;

    /// <summary>Flowers in the air and on the ground.</summary>
    internal (int Falling, int Resting) Counts => (_kinds.Sum(kind => kind.Flowers.Falling), _kinds.Sum(kind => kind.Flowers.Resting));

    /// <summary>
    /// Lets the trees in the garden shed and moves the flowers. A tree seen for the first time starts with flowers on the
    /// ground around it. <paramref name="floor"/> gives the height of ground or water at x, z.
    /// </summary>
    internal void Advance(WorldPlacedObjects placed, double delta, double seconds, double strength, Func<double, double, double> floor)
    {
        foreach (var (uid, tree) in placed)
        {
            if (!tree.Shown || Color(tree.Asset) is not { } color) continue;
            var flowers = Of(tree.Asset, color);
            var height = (float)WorldAssetCanon.Size(tree.Asset) * tree.Scale.Y;
            var root = tree.Translation with { Z = -tree.Translation.Z };
            if (!_due.TryGetValue(uid, out var due))
                flowers.Carpet(root, height, WorldFallingFlowers.CarpetPerTree, seconds, strength, floor);
            due += delta * WorldFallingFlowers.ShedRate(WorldWind.At(root.X, root.Z, seconds, strength));
            for (; due >= 1; due--) flowers.Shed(root, height);
            _due[uid] = due;
        }
        for (var i = 0; i < _kinds.Count; i++) _kinds[i].Flowers.Advance((float)delta, seconds, strength, floor);
    }

    /// <summary>The colour of the flowers a tree sheds, as on the tree (scripts/build-fruit-trees.mjs), or null when it sheds none.</summary>
    internal static Vector3? Color(string asset) => asset switch
    {
        "flora.ipe-yellow" => new(.95f, .56f, .015f),
        "flora.ipe-pink" => new(.80f, .17f, .42f),
        _ => null,
    };

    private WorldFallingFlowers Of(string asset, Vector3 color)
    {
        for (var i = 0; i < _kinds.Count; i++)
            if (_kinds[i].Asset == asset) return _kinds[i].Flowers;
        var kind = new Kind(asset, color, new WorldFallingFlowers(PerKind, random));
        _kinds.Add(kind);
        return kind.Flowers;
    }
}
