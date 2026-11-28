namespace Ultima.Npc;

/// <summary>Display the line and read it aloud when speech is enabled.</summary>
public sealed record ShowLine(int LineIndex) : NpcCommand;
