namespace Ultima.Terrain;

/// <summary>What the carry button does now.</summary>
internal enum PlayerCarryAction
{
    /// <summary>The hands are free: take an object.</summary>
    Grab,

    /// <summary>Put the lifted object down.</summary>
    PutDown,

    /// <summary>Let go of the dragged object.</summary>
    Release,

    /// <summary>Nothing: the player needs both feet on the ground.</summary>
    NoFooting
}
