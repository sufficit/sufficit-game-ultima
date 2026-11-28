namespace Ultima.Missions;

public sealed record MissionDefinition(string Id, string Title, string Station, MissionObjective[] Objectives);
