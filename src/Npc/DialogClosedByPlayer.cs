namespace Ultima.Npc;

/// <summary>The player closed the dialogue (Esc or B).</summary>
public sealed record DialogClosedByPlayer(long NowMs) : GameEvent(NowMs);
