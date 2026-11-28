namespace Ultima.Npc;

/// <summary>The game API supplied new opening lines.</summary>
public sealed record IntroLinesChanged(long NowMs, string Speaker, string[] Lines) : GameEvent(NowMs);
