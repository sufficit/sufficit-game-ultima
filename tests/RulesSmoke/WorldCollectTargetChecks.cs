using System.Text.Json;
using Ultima.Terrain;

// What the page learns about a collection is written with no scene, page or graphics card.
internal static class WorldCollectTargetChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Dug soil tells its material, its kind and the point",
            WorldCollectTarget.Soil("Terra", 1.5, -2) ==
            "{\"resource\":{\"item\":\"Terra\",\"kind\":\"soil\",\"x\":1.5,\"z\":-2},\"point\":{\"x\":1.5,\"z\":-2}}");
        check("A collected object tells its id, its label and the point, and no brush",
            WorldCollectTarget.Object("log:0", "test.unknown", 4, .25) ==
            "{\"resource\":{\"id\":\"log:0\",\"item\":\"test.unknown\",\"kind\":\"object\"},\"point\":{\"x\":4,\"z\":0.25}}");

        using var water = JsonDocument.Parse(WorldCollectTarget.Object("water:1", "material.water", 1, 2, (3, 4, 5.5)));
        var brush = water.RootElement.GetProperty("resource").GetProperty("brush");
        check("Collected water tells the brush that painted it",
            brush.GetProperty("x").GetDouble() == 3 && brush.GetProperty("z").GetDouble() == 4 && brush.GetProperty("r").GetDouble() == 5.5);

        using var quoted = JsonDocument.Parse(WorldCollectTarget.Object("a\"b", "test.unknown", 0, 0));
        check("A quote in an id survives the trip",
            quoted.RootElement.GetProperty("resource").GetProperty("id").GetString() == "a\"b");

        using var marked = JsonDocument.Parse(WorldCollectTarget.Marker("hit", "dig", WorldCollectTarget.Soil("Areia", 7, 8)));
        var marker = marked.RootElement.GetProperty("marker");
        check("A marker carries its name, its payload and the target",
            marker.GetProperty("name").GetString() == "hit" && marker.GetProperty("payload").GetString() == "dig" &&
            marker.GetProperty("target").GetProperty("resource").GetProperty("item").GetString() == "Areia");
        using var empty = JsonDocument.Parse(WorldCollectTarget.Marker("hit", "", WorldCollectTarget.None));
        check("A marker with nothing to collect has a null target",
            empty.RootElement.GetProperty("marker").GetProperty("target").ValueKind == JsonValueKind.Null);
    }
}
