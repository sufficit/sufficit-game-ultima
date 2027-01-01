using Ultima.Terrain;

// The place of each character of a scene, chosen without a view.
internal static class WorldCastPlacesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        WorldCastSeat first = new(1, 1, 0, .4), second = new(3, 1, 0, .4), sofa = new(8, 8, 1, -.3), counter = new(5, 0, 0, .2);
        WorldCastSeat left = new(6, 6, 1, .1), right = new(7, 6, -1, .1);
        WorldCastPlaces places = new([first, second], [left, right], [sofa], counter);
        WorldCastEntry[] roster =
        [
            new(null, "working"), new("reception", "working"), new("visitor", "waiting", 4), new("meeting", "working", 1),
            new("lounge", "idle", 0), new(null, "idle"), new(null, "idle", -1, 1), new(null, "working", -1, 3),
        ];
        var host = places.Host(roster);
        var homes = places.Homes(roster, host);
        check("The first character at the counter hosts, and none does without a counter",
            host == 1 && new WorldCastPlaces([first], [], [], null).Host(roster) == -1);
        check("Whoever works sits at the desk and the host stands at the counter",
            homes[0] == first && homes[1] == counter with { Slide = 0 });
        check("Visitors stand in rows of three before the counter",
            homes[2].X == 5 && Math.Abs(homes[2].Z - 2.45) < 1e-9 && homes[2].Yaw == Math.PI);
        check("A meeting spot is one side of a meeting place, standing", homes[3] == right with { Slide = 0 });
        check("The lounge takes its spot and then whoever is idle while seats remain",
            homes[4] == sofa && homes[5] == sofa && homes[6] == second with { Slide = 0 });
        check("Characters beyond the desks stand past the last one",
            Math.Abs(homes[7].X - 4.8) < 1e-9 && homes[7].Z == 1 && homes[7].Slide == 0);
        check("A task stays at the counter or the desk, and follows a visitor without one",
            places.Desk(roster[1], 1, host) == counter && places.Desk(roster[0], 0, host) == first &&
            places.Desk(roster[6], 6, host) == second && places.Desk(roster[2], 2, host) is null);
        check("Only a character with nobody shows its state in the body",
            WorldCastPlaces.Alone(roster[0], 0, host) && !WorldCastPlaces.Alone(roster[1], 1, host) &&
            !WorldCastPlaces.Alone(roster[2], 2, host) && !WorldCastPlaces.Alone(roster[3], 3, host));
        WorldGround ground = new();
        check("The line of a task stands on the ground at its desk, and a visitor without one has none",
            places.TaskPlace(roster[0], 0, host, ground) == (1, ground.Surface.Height(1, 1) + PlayerSimulation.StandGap, 1) &&
            places.TaskPlace(roster[2], 2, host, ground) is null);
        WorldSceneCast cast = new();
        cast.Configure([first, second with { Yaw = .5 }, sofa], places.Meetings);
        cast.Plan([1, 2, 3], []);
        check("Each character heads for its home and faces as it says",
            cast.Destination(1) == (1, 1, 0) && cast.Destination(2) == (3, 1, .5) && cast.Destination(3) == (8, 8, 1));
        cast.Plan([1, 2, 3], [0, 1]);
        check("An exchange takes both sides of a meeting place",
            cast.Destination(1) == (6, 6, 1) && cast.Destination(2) == (7, 6, -1));
    }
}
