namespace Ultima.Terrain;

/// <summary>What happened when a player tried to take an object.</summary>
internal enum PlayerGrab
{
    /// <summary>The arms reach for it; it will be carried.</summary>
    Lifted,

    /// <summary>Too heavy to lift: it is held on the ground, to be pushed or pulled.</summary>
    Dragged,

    /// <summary>It can only be dragged, and the point to hold is too far.</summary>
    OutOfReach,

    /// <summary>This player can neither lift nor drag it.</summary>
    TooHeavy
}
