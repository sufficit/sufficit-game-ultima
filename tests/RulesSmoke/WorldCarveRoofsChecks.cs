using System.Numerics;
using System.Text.Json;
using Ultima.Terrain;

internal static class WorldCarveRoofsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // The first excavation lies below the ground around it, the second reaches it and the third has no roof height.
        var journal = new WorldEditJournal();
        using var edits = JsonDocument.Parse("""
            [{"kind":"carve","x":0,"z":0,"r":2,"y0":-3,"y1":-0.5,"rev":7},
             {"kind":"carve","x":0,"z":0,"r":2,"y0":-3,"y1":0,"rev":8},
             {"kind":"carve","x":0,"z":0,"r":2,"y0":-3,"rev":9}]
            """);
        journal.Replace(edits.RootElement);
        var roofs = new WorldCarveRoofs();
        roofs.Sync(journal.Carves, new TerrainSurface());
        check("Only a closed excavation has a rock roof", roofs.All.Count == 1 && roofs.All[0].Id == "roof:7" &&
            roofs.All[0].Radius == 2 && roofs.All[0].Translation == new Vector3(0, -.25f, 0));

        var obstacles = new PlayerObstacles();
        float Up(float x)
        {
            obstacles.Clear();
            roofs.AddTo(obstacles);
            return obstacles.CameraHit(new(x, -1.5f, .1f), Vector3.UnitY, 5);
        }
        check("The roof stops the camera at its underside and not the player",
            Math.Abs(Up(.3f) - 1) < .0001f && obstacles.Count == 0 && obstacles.Colliders.Length == 0);
        check("The camera passes beside the roof", Up(2.5f) == 5);
        roofs.Refresh(new HashSet<string> { "roof:7" });
        check("A collected roof no longer stops the camera", !roofs.All[0].Shown && Up(.3f) == 5);
        roofs.Sync([], new TerrainSurface());
        check("A roof leaves with its excavation", roofs.All.Count == 0);
    }
}
