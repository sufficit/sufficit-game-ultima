using System.Text.Json;
using Ultima.Terrain;

// What a collection takes is decided with no scene, page or graphics card.
internal static class WorldCollectPickChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        var logs = new WorldScatterSet("log:", "prop.log", [new(0, 0, 0), new(20, 0, 0)], [], []);
        var placed = new WorldPlacedObjects();
        var water = new WorldWater("water:1", new WorldEditOp("paint", 3, 4, 5.5, 0, "water", 0, 0, 0, [], null, "{}"), 0, 0, 0);

        var copy = WorldCollectPick.Of(logs, 1, null, placed, water);
        check("A scattered copy is gathered by its own id",
            copy is { Id: "log:1", Asset: "prop.log", Water: null, Action: "gather" });
        var gone = WorldCollectPick.Of(logs, -1, "left", placed, null);
        check("No copy and an object that left the map leave the soil, which is dug and never used up",
            gone is { Id: null, Action: "dig" } && !gone.IsCollected(new HashSet<string> { "placed:left" }));
        check("Only what the world already gave counts as collected",
            copy.IsCollected(new HashSet<string> { "log:1" }) && !copy.IsCollected(new HashSet<string> { "log:0" }));

        using var told = JsonDocument.Parse(WorldCollectPick.Of(null, -1, null, placed, water).Target(ground, 1, 0, 2));
        var resource = told.RootElement.GetProperty("resource");
        check("Water is gathered with the brush that painted it",
            resource.GetProperty("id").GetString() == "water:1" && resource.GetProperty("brush").GetProperty("r").GetDouble() == 5.5);
        using var soil = JsonDocument.Parse(gone.Target(ground, 1, 0, 2));
        check("The soil tells its kind", soil.RootElement.GetProperty("resource").GetProperty("kind").GetString() == "soil");
        Preview(check, ground, copy, gone);
    }

    private static void Preview(Action<string, bool> check, WorldGround ground, WorldCollectPick copy, WorldCollectPick soil)
    {
        var body = new PlayerSimulation();
        double x = body.X, y = body.HeightOnGround(ground), z = body.Z;
        var nothing = new HashSet<string>();
        check("A reachable object is marked a little larger than it is",
            WorldCollectPreview.Of(copy, body, ground, x, y, z, nothing) is { Ring: false, Scale: PlayerSession.MarkScale });
        check("Reachable soil gets a ring as wide as the pit, just above the ground",
            WorldCollectPreview.Of(soil, body, ground, x, y, z, nothing) is { Ring: true, Radius: WorldCollected.SoilRadius } ring
            && ring.X == x && ring.Y == y + PlayerSession.MarkLift && ring.Z == z);
        check("Nothing is marked where a click would be refused",
            WorldCollectPreview.Of(copy, body, ground, x, y, z, new HashSet<string> { "log:1" }) is null
            && WorldCollectPreview.Of(soil, body, ground, x + 1000, y, z, nothing) is null);
        WorldCollectMarkLayerChecks.Run(check);
    }
}
