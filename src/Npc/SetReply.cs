namespace Ultima.Npc;

/// <summary>Replace the pending line with the reply.</summary>
public sealed record SetReply(int LineIndex, string Text, string Source) : NpcCommand;
