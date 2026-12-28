namespace Ultima.Terrain;

/// <summary>Everything the engine needs to know about one kind of item. The game supplies the values.</summary>
/// <param name="Id">Catalog asset or model id.</param>
public sealed record WorldItem(string Id)
{
    /// <summary>Name shown to the player; without one the id is shown.</summary>
    public string? Name { get; init; }
    /// <summary>Largest dimension of the prototype in metres.</summary>
    public double Size { get; init; } = 1;
    /// <summary>How it is carried: 0 stays in place, 1 is a loose object, 2 is a plant that comes out with its roots.</summary>
    public int CarryKind { get; init; }
    /// <summary>Density of the material in kg/m³.</summary>
    public double Density { get; init; }
    /// <summary>Fraction of the model bounds that the material occupies.</summary>
    public double Fill { get; init; }
    public WorldItemBlocking Blocking { get; init; }
    /// <summary>Radius per unit of scale when only the trunk and the limbs block, or 0 to use the whole mesh.</summary>
    public double TrunkRadius { get; init; }
}
