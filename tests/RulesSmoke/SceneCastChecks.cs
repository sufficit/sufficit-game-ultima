using Ultima.Terrain;

internal static class SceneCastChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A 10 m by 6 m room cut by a wall along x = 5 with a doorway between z = 2 and z = 3.2.
        double[] bounds = [0, 10, 0, 6];
        double[] boxes = [4.9, 5.1, 0, 2.5, 0, 2, 4.9, 5.1, 0, 2.5, 3.2, 6, 1, 3, 0, .1, 1, 3];
        var room = new WorldSceneNavigation(bounds, boxes);
        var path = room.Path(2, 1, 8, 5);
        var corners = Enumerable.Range(0, path.Length / 2).Select(i => (X: path[i * 2], Z: path[i * 2 + 1])).ToArray();
        check("a path between two rooms ends at the goal in a few straight stretches",
            corners.Length is >= 2 and <= 5 && corners[^1] == (8, 5));
        check("every stretch of a path stays on open floor, so it uses the doorway", Enumerable.Range(0, corners.Length).All(i =>
        {
            var from = i == 0 ? (X: 2.0, Z: 1.0) : corners[i - 1];
            return Enumerable.Range(0, 41).All(step => room.Open(from.X + (corners[i].X - from.X) * step / 40, from.Z + (corners[i].Z - from.Z) * step / 40));
        }));
        check("a wall closes the floor beside it and a low floor slab does not",
            !room.Open(5, 1) && !room.Open(5.3, 1) && room.Open(5, 2.6) && room.Open(2, 2));
        var direct = room.Path(1, 4, 3, 5);
        check("an open stretch is one straight line", direct.SequenceEqual([3.0, 5.0]));
        var blocked = room.Path(2, 1, 5, 1);
        check("a goal inside furniture ends at the open floor beside it",
            blocked.Length >= 2 && room.Open(blocked[^2], blocked[^1]) && double.Hypot(blocked[^2] - 5, blocked[^1] - 1) < .8);

        var cast = new WorldSceneCast();
        cast.Configure([1, 1, 0, 2, 1, 0, 3, 1, 0], [7, 2, Math.PI / 2, 9, 2, -Math.PI / 2]);
        cast.Plan([11, 12, 13, 14], []);
        check("each character has the seat of its place in the roster, and one more stands past the last seat",
            cast.Count == 4 && cast.Destination(11) == (1, 1, 0) && cast.Destination(13) == (3, 1, 0) &&
            cast.Destination(14) is { } extra && Math.Abs(extra.X - 3.9) < 1e-9 && extra.Z == 1);
        cast.Plan([11, 12, 13, 14], [0, 1, 2, 1, 3, 0]);
        check("two characters with an open exchange meet at the meeting place, facing each other",
            cast.Destination(11) == (7, 2, Math.PI / 2) && cast.Destination(12) == (9, 2, -Math.PI / 2));
        check("with the meeting place taken, the next one walks to the other's side and faces it",
            cast.Destination(13) is { } third && Math.Abs(third.X - 9) < 1e-9 && Math.Abs(third.Z - 2.85) < 1e-9 &&
            Math.Abs(Math.Abs(third.Yaw) - Math.PI) < 1e-9);
        check("a character whose colleague is in a meeting walks to the colleague's side there",
            cast.Destination(14) is { } fourth && Math.Abs(fourth.X - 7) < 1e-9 && Math.Abs(fourth.Z - 1.15) < 1e-9);
        cast.Plan([11, 12, 13], [1, 2, 0, 1], 1);
        check("the attendant hosts incoming and outgoing conversations at the assigned counter",
            cast.Destination(12) == (2, 1, 0) && cast.Destination(13) is { } guest && Math.Abs(guest.X - 2.85) < 1e-9 &&
            cast.Destination(11) is { } otherGuest && Math.Abs(otherGuest.X - 1.15) < 1e-9);
        cast.Plan([12, 14], []);
        check("characters that left are forgotten and the rest take the seats in order",
            cast.Count == 2 && cast.Destination(11) is null && cast.Destination(12) == (1, 1, 0) && cast.Destination(14) == (2, 1, 0));
        WorldCastPlacesChecks.Run(check);
        WorldCastRosterChecks.Run(check);
        WorldCastStyleChecks.Run(check);
        WorldFaceShapeChecks.Run(check);
        WorldColourChecks.Run(check);
        WorldHairWetnessChecks.Run(check);
        WorldHairFibreChecks.Run(check);
        WorldCastTaskChecks.Run(check);
        WorldCastPortraitChecks.Run(check);
        WorldCastLabelChecks.Run(check);
        WorldLabelHeightChecks.Run(check);
        WorldLabelTurnChecks.Run(check);
        WorldWeatherAirChecks.Run(check);
        WorldWeatherNowChecks.Run(check);
        WorldHairDetailChecks.Run(check);
        WorldHairFocusChecks.Run(check);
        WorldDustSettingsChecks.Run(check);
        WorldPlayerGarmentsChecks.Run(check);
        WorldCastPoseChecks.Run(check);
    }
}
