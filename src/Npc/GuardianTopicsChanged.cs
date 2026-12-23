namespace Ultima.Npc;

/// <summary>The game replaced the topics the player can raise with the Guardian.</summary>
public sealed record GuardianTopicsChanged(long NowMs, IReadOnlyList<DialogTopic> Topics) : GameEvent(NowMs);
