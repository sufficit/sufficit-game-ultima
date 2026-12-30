using Ultima.Terrain;

// Who is out of the rain in a room is decided with no scene, page or graphics card.
internal static class WorldRoomShelterChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var room = new WorldRoomShelter();
        check("A room without boxes shelters nobody", !room.Covers(0, 0, 0));

        room.Add(0, 3, 0, 4, .2, 6);
        check("A character under a roof is sheltered", room.Covers(1.9, 0, 2.9));
        check("The edge of the roof and beyond are in the rain", !room.Covers(2, 0, 0) && !room.Covers(0, 0, 3));
        check("A box that does not clear the head is not a roof", room.Covers(0, 1.1, 0) && !room.Covers(0, 1.2, 0));

        room.Add(10, 3, 0, 1, .2, 6);
        room.Add(20, 3, 0, 6, .2, 1);
        check("A box one metre wide or deep does not shelter", !room.Covers(10, 0, 0) && !room.Covers(20, 0, 0));

        room.Add(30, 3, 0, 2, .2, 2);
        check("Any roof of the room shelters", room.Covers(30, 0, 0) && room.Covers(0, 0, 0));
    }
}
