using System.Text.Json;
using Ultima.Terrain;

// What a player reads and shares about a carried object is written with no scene, page or graphics card.
internal static class WorldCarryNoticesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const string asset = "test.unknown";
        var lifted = WorldCarryNotices.Grabbed(PlayerGrab.Lifted, asset, 2.5, false, .42);
        check("Lifting tells the object, its weight with a decimal comma and the effort",
            lifted == "Pegando test.unknown · ≈ 2,5 kg · esforço 42%");
        check("A plant in the ground is uprooted instead",
            WorldCarryNotices.Grabbed(PlayerGrab.Lifted, asset, 2.5, true, .42).StartsWith("Arrancando ", StringComparison.Ordinal));
        check("A dragged object explains how to push, pull and release it",
            WorldCarryNotices.Grabbed(PlayerGrab.Dragged, asset, 80, false, 1).StartsWith("test.unknown · ≈ 80 kg. Avance", StringComparison.Ordinal));
        check("An object that is too heavy tells its weight",
            WorldCarryNotices.Grabbed(PlayerGrab.TooHeavy, asset, 900, false, 1) == "test.unknown pesa cerca de 900 kg e está pesado demais para levantar.");

        using var plain = JsonDocument.Parse(new WorldRelocation("log:0", 4.25, 1, -6, .5, null).ShareEvent("prop.log"));
        var op = plain.RootElement.GetProperty("worldOp");
        check("The shared place carries the action, the copy and its model",
            op.GetProperty("action").GetString() == "relocate" && op.GetProperty("id").GetString() == "log:0" &&
            op.GetProperty("asset").GetString() == "prop.log");
        check("The shared place keeps the position and the turn, and no soil when there is none",
            op.GetProperty("x").GetDouble() == 4.25 && op.GetProperty("y").GetDouble() == 1 && op.GetProperty("z").GetDouble() == -6 &&
            op.GetProperty("rot").GetDouble() == .5 && !op.TryGetProperty("hollow", out _));
        using var uprooted = JsonDocument.Parse(new WorldRelocation("a\"b", 0, 0, 0, 0, new(1, 2, 3, .4, 7000)).ShareEvent("flora.x"));
        op = uprooted.RootElement.GetProperty("worldOp");
        var soil = op.GetProperty("hollow");
        check("An uprooted plant shares the soil it left, without its time, which the server sets",
            op.GetProperty("id").GetString() == "a\"b" && soil.GetProperty("x").GetDouble() == 1 && soil.GetProperty("y").GetDouble() == 2 &&
            soil.GetProperty("z").GetDouble() == 3 && soil.GetProperty("r").GetDouble() == .4 && !soil.TryGetProperty("at", out _));
    }
}
