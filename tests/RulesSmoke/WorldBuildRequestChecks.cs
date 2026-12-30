using Ultima.Terrain;

// The page's request for a building tool is read with no scene, page or graphics card.
internal static class WorldBuildRequestChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var tool = new WorldBuildTool();
        check("A request selects the tool and its settings",
            tool.Select("{\"mode\":\"place\",\"asset\":\"prop.stump\",\"r\":3,\"dh\":0.5,\"mat\":\"grass\"}") == true &&
            tool is { Mode: "place", Asset: "prop.stump", Radius: 3, Height: .5, Material: "grass" });
        check("Missing settings keep the current ones",
            tool.Select("{\"mode\":\"place\"}") == false &&
            tool is { Asset: "prop.stump", Radius: 3, Height: .5, Material: "grass" });
        check("Settings of the wrong type keep the current ones",
            tool.Select("{\"mode\":\"place\",\"asset\":7,\"r\":\"9\",\"dh\":null,\"mat\":false}") == false &&
            tool is { Asset: "prop.stump", Radius: 3, Height: .5, Material: "grass" });
        check("A size beyond the limit is held at it",
            tool.Select("{\"mode\":\"place\",\"r\":100}") == false && tool.Radius == WorldBuildTool.MaximumRadius);
        check("A request that is not an object changes nothing", tool.Select("[]") is null && tool.Mode == "place");
        check("A request without a mode turns the tool off", tool.Select("{}") == true && tool.Mode == "off");
    }
}
