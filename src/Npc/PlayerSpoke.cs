namespace Ultima.Npc;

/// <summary>The player submitted free text in the current dialogue.</summary>
public sealed record PlayerSpoke(long NowMs, string Text) : GameEvent(NowMs);
