using Ultima.Terrain;

// Sitting, standing and showing a state, followed without a view.
internal static class WorldCastPoseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        WorldCastSeat chair = new(2, 3, 0, .4), sofa = new(2, 3, 0, -.3), spot = new(2, 3, 0);
        WorldCastPose pose = new();
        check("Whoever has a seat keeps its place", pose.Settle(chair, "working") == chair);
        check("A character on its way to the seat stands", pose.Advance(2.2, 3, 0, .1) == (false, false) && pose.Drop == 0);
        check("At the seat, facing it, the body sits", pose.Advance(2.05, 3, 0, .1) == (true, false) && pose is { Slide: .4, Drop: .23f });
        check("Facing elsewhere it stands up, in one last seat frame",
            pose.Advance(2, 3, 1, .1) == (true, false) && pose.Drop == 0 && pose.Advance(2, 3, 1, .1) == (false, false));
        check("Standing, the forearms hang straight", pose.Elbow == 0);
        pose.Settle(sofa, null);
        pose.Advance(2, 3, 0, .1);
        check("A seat reached backwards is higher", pose is { Slide: -.3, Drop: .12f });
        check("A seated body bends both legs alike and rests its forearms",
            pose.Elbow == -.9 && WorldCastPose.SeatedShoulder == -.38 &&
            WorldCastPose.SeatedLegs.SequenceEqual([-1.48, 1.5, 0, -1.48, 1.5, 0]));

        pose = new();
        check("Whoever is away turns its back, unless seated",
            pose.Settle(spot, "away") == spot with { Yaw = Math.PI } && pose.Settle(chair, "away") == chair);
        pose.Settle(spot, "waiting");
        check("A state eases in at the place", pose.Advance(2, 3, 0, .1) == (false, true) && pose is { State: "waiting", Weight: > .2 and < .4 });
        pose.Advance(2, 3, 0, 1);
        pose.Settle(spot, "queued");
        pose.Advance(2, 3, 0, .1);
        check("A new state waits for the previous one to ease out", pose is { State: "waiting", Weight: > .6 and < .8 });
        pose.Advance(2, 3, 0, 1);
        pose.Advance(2, 3, 0, .1);
        check("Then the new state eases in", pose is { State: "queued", Weight: > .2 and < .4 });
        pose.Advance(4, 3, 0, 1);
        check("Away from its place the body returns to idle", pose.Weight == 0);
        pose.Settle(spot, "unknown");
        pose.Advance(2, 3, 0, .1);
        check("Any other state is idle", pose.State == "idle");
    }
}
