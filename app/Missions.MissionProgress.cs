namespace Ultima.Missions;

public sealed record MissionProgress(string Kind, string Target, int Count, int Required);
