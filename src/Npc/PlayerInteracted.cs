namespace Ultima.Npc;

/// <summary>The player interacted with a character (E or A).</summary>
public sealed record PlayerInteracted(long NowMs) : GameEvent(NowMs);
