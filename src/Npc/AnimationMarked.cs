namespace Ultima.Npc;

public sealed record AnimationMarked(long NowMs, string Name, string Payload, System.Text.Json.JsonElement Target) : GameEvent(NowMs);
