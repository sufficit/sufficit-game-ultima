namespace Ultima.Terrain;

/// <summary>When an item stops the player.</summary>
internal enum WorldItemBlocking
{
    /// <summary>Only when someone planted it. Items the game does not define behave this way.</summary>
    WhenPlanted,
    /// <summary>Always, under its own name.</summary>
    Always,
    /// <summary>Never: low vegetation the player walks through.</summary>
    Never,
}
