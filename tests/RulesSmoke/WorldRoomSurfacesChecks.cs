using System.Numerics;
using Ultima.Terrain;

// Which boxes of a room are one surface, and which station is marked, is decided with no scene, page or graphics card.
internal static class WorldRoomSurfacesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldRoomSurfaces Room(bool walked)
        {
            var room = new WorldRoomSurfaces(["desk", "door"], walked);
            var box = new WorldRoomSurfaces.Box(1, 2, 3, 4, 5, 6);
            room.Add(box, "#FF0000", null, "desk");
            room.Add(box, "#FF0000", "glass", "door");
            room.Add(box with { X = 9 }, "#FF0000", null, "desk");
            room.Add(box, "#FF0000", null, null);
            return room;
        }

        var room = Room(false);
        var red = new Vector3(1, 0, 0);
        check("Boxes of one colour, finish and station are one surface, in the order added",
            room.All.Count == 3 && room.All[0].Boxes.Count == 2 && room.All[0].Boxes[1].X == 9 && room.All[1].Finish == "glass");
        check("The first station of a room starts chosen", room.Station == "desk" &&
            room.Colour(room.All[0]) == new Vector4(WorldRoomSurfaces.Chosen, 1) && room.Colour(room.All[1]) == new Vector4(red, .25f));
        check("Choosing another station moves the mark and keeps the glass clear", room.Choose("door") &&
            room.Colour(room.All[0]) == new Vector4(red, 1) && room.Colour(room.All[1]) == new Vector4(WorldRoomSurfaces.Chosen, .25f));
        check("A station the room does not have changes nothing", !room.Choose("roof") && room.Station == "door");
        check("A box of no station is never marked", room.Colour(room.All[2]) == new Vector4(red, 1));

        var walked = Room(true);
        check("A room the player walks in marks no station", walked.All.Count == 2 && walked.All[0].Boxes.Count == 3 &&
            walked.All.All(surface => walked.Colour(surface) == new Vector4(red, surface.Look.Opacity)));
        check("A room without stations has none chosen", new WorldRoomSurfaces([], false).Station == "");
    }
}
