namespace Ultima.Npc;

/// <summary>The player selected an authored topic in the current dialogue.</summary>
public sealed record DialogTopicSelected(long NowMs, string Id) : GameEvent(NowMs);
