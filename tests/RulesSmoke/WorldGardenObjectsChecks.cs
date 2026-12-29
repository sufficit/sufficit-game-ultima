using System.Numerics;
using System.Text.Json;
using Ultima.Terrain;

internal static class WorldGardenObjectsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A pyramid one metre high, scattered twice and placed once, beside a closed excavation.
        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var shape = new ObstacleShape([a, b, top, b, c, top, c, a, top]);
        using var carve = JsonDocument.Parse("""[{"kind":"carve","x":0,"z":0,"r":2,"y0":-3,"y1":-0.5,"rev":7}]""");
        var edits = new WorldEditJournal();
        edits.Replace(carve.RootElement);
        var surface = new TerrainSurface();

        var garden = new WorldGardenObjects<WorldScatterSet>();
        var player = new PlayerSession();
        check("The player's collision is built before the first frame", garden.IsStale(player));
        garden.Block(player);
        check("An unchanged garden is not built again", !garden.IsStale(player) && garden.Obstacles.Count == 0);

        var logs = new WorldScatterSet("log:", "prop.log", [new(10, 0, 0), new(20, 0, 0)], [], [], shape, .5);
        garden.Scatters.Add(logs, (_, _) => 0, edits);
        garden.Placed.Set("one", new("test.pyramid", new(30, 0, 0), Quaternion.Identity, Vector3.One, true, .5, () => shape));
        garden.Roofs.Sync(edits.Carves, surface);
        garden.Touch();
        check("A change asks for a new collision", garden.IsStale(player));
        garden.Block(player);
        check("Scattered and placed objects block the player together", !garden.IsStale(player) && garden.Obstacles.Count == 3);
        check("The roof of an excavation stops the camera only",
            Math.Abs(garden.Obstacles.CameraHit(new(.3f, -1.5f, .1f), Vector3.UnitY, 5) - 1) < .0001f);
        garden.Block(player, logs, 0);
        check("The carried copy does not block", garden.Obstacles.Count == 2);

        player.ConfigureProfile("{\"height\":1.9}", surface);
        check("A new body asks for the garden's collision again", garden.IsStale(player));
        garden.Block(player);
        check("The new body has the garden's collision", !garden.IsStale(player) && garden.Obstacles.Count == 3);
    }
}
