namespace Ultima.Terrain;

/// <summary>A character of an authored scene as the engine keeps it: its pose, its looks and its label.</summary>
internal sealed class WorldCastMember(string id)
{
    /// <summary>The id the outside data gives the character.</summary>
    internal string Id => id;

    /// <summary>Whether it sits, stands or shows its state with the body.</summary>
    internal WorldCastPose Pose { get; } = new();

    /// <summary>The looks its entry asks for.</summary>
    internal WorldCastStyle Style { get; set; }

    /// <summary>What its label shows, or null before the first one.</summary>
    internal WorldCastLabel? Label { get; set; }
}
