using System.Text.Json;
using Ultima.Terrain;

internal static class WorldBuildToolChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static JsonElement Answer(WorldBuildTool tool, double x, double y, double z) =>
            JsonDocument.Parse(tool.Click(x, y, z)).RootElement;

        var tool = new WorldBuildTool();
        check("An idle tool ignores clicks", tool.Click(1, 2, 3) == "");

        tool.Select("raise", "", 3, .5, "");
        var raise = Answer(tool, 1.23456, 0, -2.0004).GetProperty("op");
        tool.Select("dig", "", 0, 0, "");
        var dig = Answer(tool, 0, 0, 0).GetProperty("op");
        check("Raise and dig sculpt with the radius and height, rounded half up to the millimetre",
            raise.GetProperty("action").GetString() == "sculpt" && raise.GetProperty("x").GetDouble() == 1.235 &&
            raise.GetProperty("z").GetDouble() == -2 && raise.GetProperty("r").GetDouble() == 3 &&
            raise.GetProperty("dh").GetDouble() == .5 && dig.GetProperty("dh").GetDouble() == -.5);

        tool.Select("paint", "", 20, double.NaN, "grass");
        check("Settings stay in range and invalid numbers fall back to the defaults",
            tool.Radius == WorldBuildTool.MaximumRadius && tool.Height == WorldBuildTool.DefaultHeight && tool.Material == "grass");

        tool.Select("passage", "", 2, 0, "");
        var first = Answer(tool, 1, 0, 1);
        var second = Answer(tool, 4, 0, 5);
        var passage = second.GetProperty("op");
        check("A passage takes two clicks and lowers the ground between them",
            first.GetProperty("buildMode").GetString() == "passage-b" && !first.TryGetProperty("op", out _) &&
            passage.GetProperty("x1").GetDouble() == 1 && passage.GetProperty("z2").GetDouble() == 5 &&
            passage.GetProperty("dh").GetDouble() == WorldBuildTool.PassageDepth &&
            second.GetProperty("buildMode").GetString() == "passage");

        tool.Select("cave", "", 6, 0, "");
        var cave = Answer(tool, 0, 10, 0).GetProperty("op");
        check("A cave widens the radius by one metre up to six and starts three metres down",
            cave.GetProperty("r").GetDouble() == WorldBuildTool.MaximumCaveRadius && cave.GetProperty("y0").GetDouble() == 7 &&
            cave.GetProperty("depth").GetDouble() == 3);

        tool.Select("tunnel", "", 0, 0, "");
        var one = Answer(tool, 0, 1, 0);
        Answer(tool, 1, 1, 0);
        var third = Answer(tool, 2, 1, 0);
        var tunnel = third.GetProperty("op");
        check("A tunnel collects three points with a guide, then sends them with a radius of at most three",
            one.GetProperty("guide").GetArrayLength() == 1 && tunnel.GetProperty("points").GetArrayLength() == 3 &&
            tunnel.GetProperty("r").GetDouble() == WorldBuildTool.MaximumTunnelRadius && third.GetProperty("guide").GetArrayLength() == 0);

        tool.Select("place", "", 0, 0, "");
        var withoutAsset = tool.Click(0, 0, 0);
        tool.Select("place", "prop.stump", 0, 0, "");
        var place = Answer(tool, 1, 2, 3).GetProperty("op");
        check("Placing needs an asset and sends it at the clicked point",
            withoutAsset == "" && place.GetProperty("asset").GetString() == "prop.stump" && place.GetProperty("y").GetDouble() == 2);
    }
}
