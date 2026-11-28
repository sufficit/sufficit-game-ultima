namespace Ultima.Npc;

public sealed record ResolveAnimationMark(string Name, string Payload, System.Text.Json.JsonElement Target) : NpcCommand;
