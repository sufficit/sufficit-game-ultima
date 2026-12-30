namespace Ultima.Terrain;

/// <summary>
/// The words a label shows: what the label font can draw, cut to the room each kind of label has.
/// It uses no renderer type.
/// </summary>
internal static class WorldLabelText
{
    /// <summary>The most letters a name, a character's task and a wall sign show.</summary>
    internal const int NameLetters = 24, TaskLetters = 32, SignLetters = 64;

    /// <summary>The name above a player; empty when there is none to show.</summary>
    internal static string Name(string? name) => WorldLabelFont.Plain(name ?? "", NameLetters).Trim();

    /// <summary>The task above a character, before its age is added.</summary>
    internal static string Task(string task) => WorldLabelFont.Plain(task, TaskLetters).Trim();

    /// <summary>The text of a wall sign, with its spacing as written.</summary>
    internal static string Sign(string text) => WorldLabelFont.Plain(text, SignLetters);
}
