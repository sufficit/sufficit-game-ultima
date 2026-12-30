using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// What the label of a scene character shows: its name, its task and its portrait. Two equal labels need no new drawing.
/// It uses no renderer type.
/// </summary>
internal readonly record struct WorldCastLabel(string Name, string Caption, string? Badge)
{
    /// <summary>The longest portrait data accepted, in characters; a longer one is ignored.</summary>
    internal const int MaxBadge = 65_536;

    /// <summary>The name written above the body; a character without a name is an NPC.</summary>
    internal string Title => Name.Length == 0 ? "NPC" : Name;

    /// <summary>Reads the label from a character's entry, whose portrait is the badge of its profile.</summary>
    internal static WorldCastLabel Read(string name, WorldCastTask task, JsonElement entry)
    {
        var badge = entry.TryGetProperty("profile", out var profile) && profile.ValueKind == JsonValueKind.Object &&
            profile.TryGetProperty("badge", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return new(name, task.Caption, badge?.Length > MaxBadge ? null : badge);
    }
}
