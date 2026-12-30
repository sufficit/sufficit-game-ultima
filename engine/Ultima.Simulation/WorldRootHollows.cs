using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The bare soil uprooted plants left, by the plant's resource id: where it is, since when, and how much of it the grass
/// has not taken back yet. It uses no renderer type; the scene draws each patch.
/// </summary>
internal sealed class WorldRootHollows
{
    /// <summary>Metres the bare soil stands above the foot of the plant, so the ground does not hide it.</summary>
    internal const double Lift = .012;

    /// <summary>Radius of the bare soil for each metre of root radius.</summary>
    internal const double Spread = 1.25;

    /// <summary>Share of the root's depth that the centre of the clod hangs below the foot of the plant.</summary>
    internal const double ClodDrop = .45;

    /// <summary>Half the thickness in metres of the bare soil, a thin patch over the ground.</summary>
    internal const float HalfThickness = .006f;

    /// <summary>How rough the soil is, from 0 (mirror) to 1.</summary>
    internal const float Roughness = .96f;

    /// <summary>The dark brown of freshly turned soil, the same on the clod and on the patch.</summary>
    internal static Vector3 Colour { get; } = new(.133f, .060f, .025f);

    private const double DayMs = 86400000;
    private readonly Dictionary<string, WorldRootHollow> _all = new(StringComparer.Ordinal);

    /// <summary>Every patch, including those the grass already closed.</summary>
    internal IReadOnlyDictionary<string, WorldRootHollow> All => _all;

    /// <summary>
    /// Opens the soil where a plant stood, in engine axes; <paramref name="bottom"/> is its foot relative to that place.
    /// Millimetres are enough, and are what the players share.
    /// </summary>
    internal void Uproot(string id, double x, double y, double z, double bottom, double rootRadius, double nowMs) =>
        _all[id] = new(Math.Round(x, 3), Math.Round(y + bottom + Lift, 3), Math.Round(z, 3), rootRadius * Spread, nowMs);

    /// <summary>Takes the soil a shared record keeps; false when it has none or that uprooting is already known.</summary>
    internal bool Record(WorldRelocation record)
    {
        if (record.Hollow is not { } hollow || _all.TryGetValue(record.Id, out var known) && known.SinceMs == hollow.SinceMs) return false;
        _all[record.Id] = hollow;
        return true;
    }

    /// <summary>The plant is back in the ground.</summary>
    internal void Replant(string id) => _all.Remove(id);

    /// <summary>
    /// Height of the centre of the clod an uprooted plant carries, relative to the plant's place;
    /// <paramref name="bottom"/> is its foot relative to that place.
    /// </summary>
    internal static double ClodHeight(double bottom, double rootDepth) => bottom - rootDepth * ClodDrop;

    /// <summary>Radius in metres still bare at a world time, zero once the grass closed it.</summary>
    internal static double Bare(WorldRootHollow hollow, double nowMs) =>
        WorldAssetPhysics.BarePatchRadius(hollow.Radius, (nowMs - hollow.SinceMs) / DayMs);
}
