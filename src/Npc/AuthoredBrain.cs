namespace Ultima.Npc;

/// <summary>Speaks only the lines and topics written for it, without AI.</summary>
public sealed class AuthoredBrain(string speaker, IEnumerable<string> lines, IReadOnlyList<DialogTopic> topics)
    : DialogBrain(speaker, [.. lines.Select(line => new DialogLine(speaker, line))], topics);
