using Ultima.Terrain;

// A whole room is built from its boxes with no scene, page or graphics card.
internal static class WorldRoomChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var room = new WorldRoom(["desk"], [-5, 5, -4, 4]);
        room.Add(new(0, 3, 0, 4, .2, 4), "#FFFFFF", null, null, false);
        room.Add(new(2, 1, 0, 1, 2, 1), "#FF0000", "wood", "desk", true);
        room.AddInvisible(new(-2, 1, 0, 1, 2, 1));
        check("Only solid and invisible boxes of a room stop the player, the drawn ones first",
            room.Solids.Visible == 1 && room.Solids.Bounds.SequenceEqual([1.5, 2.5, 0, 2, -.5, .5, -2.5, -1.5, 0, 2, -.5, .5]));
        check("A ceiling that is not solid still keeps the rain off", room.Shelter.Covers(0, 0, 0) && !room.Shelter.Covers(3, 0, 0));
        check("Every drawn box of a room has a surface and the invisible ones have none",
            room.Surfaces.All.Count == 2 && room.Surfaces.All.Sum(surface => surface.Boxes.Count) == 2);
        check("A walking area means that no station is marked", room.Surfaces.All.All(surface => surface.Station is null));

        var seen = new WorldRoom(["desk"], []);
        seen.Add(new(2, 1, 0, 1, 2, 1), "#FF0000", "wood", "desk", true);
        check("A room without a walking area marks its station", seen.Walk.Length == 0 && seen.Surfaces.All[0].Station == "desk");
    }
}
