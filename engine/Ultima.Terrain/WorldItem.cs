namespace Ultima.Terrain;

/// <summary>Everything the engine needs to know about one kind of item. The game supplies the values.</summary>
/// <param name="Id">Catalog asset or model id.</param>
internal sealed record WorldItem(string Id)
{
    /// <summary>Name shown to the player; without one the id is shown.</summary>
    internal string? Name { get; init; }
    /// <summary>Largest dimension of the prototype in metres.</summary>
    internal double Size { get; init; } = 1;
    /// <summary>How it is carried: 0 stays in place, 1 is a loose object, 2 is a plant that comes out with its roots.</summary>
    internal int CarryKind { get; init; }
    /// <summary>Density of the material in kg/m³.</summary>
    internal double Density { get; init; }
    /// <summary>Fraction of the model bounds that the material occupies.</summary>
    internal double Fill { get; init; }
    internal WorldItemBlocking Blocking { get; init; }
    /// <summary>Radius per unit of scale when only the trunk blocks, or 0 to use the whole mesh.</summary>
    internal double TrunkRadius { get; init; }
}
