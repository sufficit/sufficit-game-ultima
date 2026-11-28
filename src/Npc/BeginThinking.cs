namespace Ultima.Npc;

/// <summary>Show that a reply to the player is pending.</summary>
public sealed record BeginThinking(int LineIndex) : NpcCommand;
