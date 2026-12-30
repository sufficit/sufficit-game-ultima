using System.Text.Json;
using Ultima.Terrain;

// The commands of the building tools are written with no scene, page or graphics card.
internal static class WorldBuildCommandChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static string Operation(string answer)
        {
            using var document = JsonDocument.Parse(answer);
            return WorldBuildCommand.Operation(document.RootElement, "c1000a");
        }

        check("A click's id joins its number and a four-digit salt",
            WorldBuildCommand.ClientId(12, 10) == "c12000a" && WorldBuildCommand.ClientId(1, WorldBuildCommand.SaltLimit - 1) == "c1ffff");
        check("Removing names the placement and the click",
            WorldBuildCommand.Remove("p1", "c1000a") == "{\"action\":\"remove\",\"uid\":\"p1\",\"cid\":\"c1000a\"}");
        using (var odd = JsonDocument.Parse(WorldBuildCommand.Remove("a\"b\\c", "c1000a")))
            check("A placement's name cannot break the command", odd.RootElement.GetProperty("uid").GetString() == "a\"b\\c");
        check("An operation keeps its fields and gains the click",
            Operation("{\"op\":{\"action\":\"sculpt\",\"r\":2.5}}") == "{\"action\":\"sculpt\",\"r\":2.5,\"cid\":\"c1000a\"}");
        check("An answer without an operation sends nothing",
            Operation("{\"guide\":[]}") == "" && Operation("{\"op\":null}") == "");

        var tool = new WorldBuildTool();
        tool.Select("raise", "", 3, .5, "");
        using var sent = JsonDocument.Parse(Operation(tool.Click(1, 2, 3)));
        check("The tool's own answer becomes a valid command",
            sent.RootElement.TryGetProperty("action", out _) && sent.RootElement.GetProperty("cid").GetString() == "c1000a");
    }
}
