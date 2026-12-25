using Ultima.Terrain;

namespace Ultima.Environments;

/// <summary>
/// What one environment changes in an item, by id; what it leaves out stays as it was. An id the game does not have
/// becomes a new item. The fields mean the same as in <see cref="WorldItem"/>.
/// </summary>
public sealed record ItemSettings(string Id, string? Name = null, double? Size = null, int? CarryKind = null,
    double? Density = null, double? Fill = null, WorldItemBlocking? Blocking = null, double? TrunkRadius = null)
{
    internal bool IsValid() => Id is { Length: >= 1 and <= 64 } &&
        (Name is null || (!string.IsNullOrWhiteSpace(Name) && Name.Length <= 80)) &&
        Size is null or (> 0 and <= 100) && CarryKind is null or (>= 0 and <= 2) &&
        Density is null or (>= 0 and <= 25000) && Fill is null or (>= 0 and <= 1) &&
        (Blocking is not { } blocking || Enum.IsDefined(blocking)) && TrunkRadius is null or (>= 0 and <= 10);

    internal WorldItem Apply(WorldItem item) => item with
    {
        Name = Name ?? item.Name, Size = Size ?? item.Size, CarryKind = CarryKind ?? item.CarryKind,
        Density = Density ?? item.Density, Fill = Fill ?? item.Fill, Blocking = Blocking ?? item.Blocking,
        TrunkRadius = TrunkRadius ?? item.TrunkRadius,
    };
}
