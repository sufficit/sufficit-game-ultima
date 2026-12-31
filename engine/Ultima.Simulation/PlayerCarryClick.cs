namespace Ultima.Terrain;

/// <summary>What a click on the world does for the hands, outside the build tools.</summary>
internal enum PlayerCarryClick
{
    /// <summary>The hands are free: take the object under the pointer.</summary>
    Grab,

    /// <summary>Move the grip on the dragged object towards the pointed place.</summary>
    Aim,

    /// <summary>Nothing: the hands are busy.</summary>
    Nothing
}
