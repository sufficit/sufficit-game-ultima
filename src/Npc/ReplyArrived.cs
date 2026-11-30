namespace Ultima.Npc;

/// <summary>
/// An asynchronous reply arrived from an AI provider, the game API, or a local fallback.
/// </summary>
public sealed record ReplyArrived(long NowMs, string Reply, string Source, bool Restored = false) : GameEvent(NowMs);
