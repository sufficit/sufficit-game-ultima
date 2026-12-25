namespace Ultima.Environments;

/// <summary>The opening lines of one character, the topics the player may ask about and the name shown, when not the usual one.</summary>
public sealed record CharacterDialogue(string[] Lines, DialogueTopicSettings[]? Topics = null, string? Name = null)
{
    internal bool IsValid() => Lines is { Length: >= 1 and <= 12 } && Lines.All(line => Text(line, 500)) &&
        (Name is null || Text(Name, 60)) &&
        (Topics is null || (Topics.Length <= 8 && Topics.All(topic => topic?.IsValid() == true) &&
            Topics.Select(topic => topic.Id).Distinct(StringComparer.Ordinal).Count() == Topics.Length));

    internal static bool Text(string? value, int limit) => !string.IsNullOrWhiteSpace(value) && value.Length <= limit;
}
