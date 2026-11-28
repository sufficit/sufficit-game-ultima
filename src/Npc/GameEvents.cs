namespace Ultima.Npc;

/// <summary>Gameplay event queued by input, networking, or a language model.</summary>
public abstract record GameEvent(long NowMs);
