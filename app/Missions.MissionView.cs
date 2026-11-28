namespace Ultima.Missions;

public sealed record MissionView(string Id, string Title, string Station, MissionProgress[] Objectives, MissionEvent? LastEvent)
{
    public bool Complete => Objectives.All(objective => objective.Count >= objective.Required);
}
