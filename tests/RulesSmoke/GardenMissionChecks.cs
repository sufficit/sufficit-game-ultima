using Ultima.Missions;
using Ultima.Npc;

/// <summary>The first mission from the Guardian's request to its reward, and the topics she offers on the way.</summary>
internal static class GardenMissionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var start = GardenMission.Start;
        check("The mission ignores collecting, planting and finishing before it is accepted",
            ReferenceEquals(start.Collect("object"), start) && ReferenceEquals(start.Plant(GardenMission.FlowerAsset), start) &&
            ReferenceEquals(start.Choose(GardenMission.FinishTopic), start));
        var gathering = start.Choose(GardenMission.AcceptTopic);
        check("Accepting starts the gathering", gathering is { Stage: MissionStage.Gathering, Gathered: 0 });
        check("Soil does not count as a gathered object", ReferenceEquals(gathering.Collect("soil"), gathering));
        var two = gathering.Collect("object").Collect("object");
        var planting = two.Collect("object");
        check("The third object opens the planting", two is { Stage: MissionStage.Gathering, Gathered: 2 } && planting.Stage == MissionStage.Planting);
        check("Only flowers complete the planting", ReferenceEquals(planting.Plant("prop.log"), planting));
        var returning = planting.Plant(GardenMission.FlowerAsset);
        var done = returning.Choose(GardenMission.FinishTopic);
        check("Returning to the Guardian completes the mission", returning.Stage == MissionStage.Returning && done.Stage == MissionStage.Done);
        check("A completed mission cannot be repeated", done.Topics().Count == 0 && ReferenceEquals(done.Choose(GardenMission.AcceptTopic), done));
        check("Only a completed mission can be dismissed", done.Dismiss().Dismissed && ReferenceEquals(planting.Dismiss(), planting));
        check("Saved progress is restored", GardenMission.Restore(two) == two && GardenMission.Restore(returning) == returning &&
            GardenMission.Restore(done.Dismiss()) == done.Dismiss());
        check("Invalid saved progress is repaired", GardenMission.Restore(null) == start &&
            GardenMission.Restore(new((MissionStage)99, 1)) == start &&
            GardenMission.Restore(new(MissionStage.Gathering, 9)).Stage == MissionStage.Planting &&
            GardenMission.Restore(new(MissionStage.Gathering, -4)).Gathered == 0);

        var npc = new NpcScheduler();
        var near = new WorldSnapshot(0, 0, true, false, false, false, 1000);
        npc.Submit(new GuardianTopicsChanged(1, start.Topics()));
        check("Changing topics does not open the dialogue", npc.Tick(near).Count == 0);
        npc.Submit(new PlayerInteracted(2));
        check("The Guardian offers the mission", npc.Tick(near).Single().View!.Choices.Single().Id == GardenMission.AcceptTopic);
        npc.Submit(new DialogTopicSelected(3, GardenMission.AcceptTopic));
        npc.Submit(new GuardianTopicsChanged(4, gathering.Topics()));
        var view = npc.Tick(near)[^1].View!;
        check("Accepting keeps her answer on screen and removes the offer",
            view.Choices.Count == 0 && view.NpcId == NpcScheduler.GuardianId && view.Lines[view.CurrentLine].Text == start.Topics()[0].Reply);
    }
}
