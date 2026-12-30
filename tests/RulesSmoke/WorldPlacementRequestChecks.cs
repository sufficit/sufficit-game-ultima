using Ultima.Terrain;

// The map's objects are read and ordered with no scene, page or graphics card.
internal static class WorldPlacementRequestChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const string map = """
            [{"uid":"far","asset":"a","x":9,"z":0},
             {"uid":"lost","asset":"b"},
             {"uid":"near","asset":"c","x":1,"z":1},
             {"uid":"twin","asset":"d","x":1,"z":1},
             {"asset":"no-uid","x":0,"z":0},
             {"uid":"no-asset","x":0,"z":0},
             {"uid":7,"asset":"e","x":0,"z":0}]
            """;
        check("The map's objects come nearest to the player first, ties in the server's order, without a position last",
            Order(map, 0, 0) == "near,twin,far,lost");
        check("The order follows where the player is", Order(map, 10, 0) == "far,near,twin,lost");
        check("An empty map asks for nothing", Order("[]", 0, 0) == "");

        var first = WorldPlacementRequest.Read(map, 0, 0)[0];
        check("A request keeps its asset and the placement as sent",
            first.Asset == "c" && first.Placement.GetProperty("x").GetDouble() == 1);

        static string Order(string json, double x, double z) =>
            string.Join(',', WorldPlacementRequest.Read(json, x, z).Select(request => request.Uid));
    }
}
