namespace Ultima.Npc;

/// <summary>Dialogue state supplied to the UI by the NPC brain.</summary>
public sealed record DialogView(
    string Speaker,
    IReadOnlyList<DialogLine> Lines,
    int CurrentLine,
    bool Thinking,
    string ReplySource,
    IReadOnlyList<DialogChoice> Choices,
    string NpcId = "");
