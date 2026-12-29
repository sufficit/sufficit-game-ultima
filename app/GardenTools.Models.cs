using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class GameWorld
{
    /// <summary>Models the Guardian can reshape; null while the model workshop is not configured.</summary>
    public Func<JsonArray?>? EditableModels { get; set; }

    /// <summary>
    /// Checks access and applies a model edit once per operation id. A repeated id returns the first receipt.
    /// </summary>
    internal (int, JsonObject) CommitModelTool(string? token, JsonObject request, string name, JsonObject arguments,
        Func<(int, JsonObject)> apply)
    {
        lock (_lock)
        {
            if (GardenToolAccess(token) is { } denied) return denied;
            if (!ReadGardenOperationId(request, out var operationId)) return (400, J.Err("invalid_garden_operation_id"));
            return ReplayGardenOperation(Session(token)!, operationId, name, arguments, apply);
        }
    }

    // Called under the world lock. The new object goes about two metres from the player, on a free side.
    internal (int, JsonObject) PlaceModel(string? token, string asset)
    {
        var player = Session(token)!;
        var spots = new[] { 0, .8, -.8, 1.6, -1.6, 2.4, -2.4, Math.PI }
            .Select(turn => (X: player.X + Math.Sin(player.Yaw + turn) * 2.2, Z: player.Z + Math.Cos(player.Yaw + turn) * 2.2))
            .ToArray();
        var spot = spots.OrderByDescending(point => Math.Min(1.6, Clearance(point.X, point.Z))).First();
        var placed = GardenEdit(token, new JsonArray(new JsonObject
        {
            ["action"] = "place", ["asset"] = asset, ["x"] = J.R(spot.X, 3), ["z"] = J.R(spot.Z, 3),
        }), requireGuardian: true);
        if (placed.Item1 == 200) Emit(new JsonObject { ["type"] = "asset_updated", ["asset"] = asset });
        return placed;
    }

    // Called under the world lock. Placements keep their id; clients fetch the new file for the same asset.
    internal (int, JsonObject) AnnounceModel(string asset)
    {
        Emit(new JsonObject { ["type"] = "asset_updated", ["asset"] = asset });
        return (200, new JsonObject { ["ok"] = true, ["applied"] = 1, ["revision"] = _revision, ["map"] = MapPublic() });
    }

    private double Clearance(double x, double z) =>
        _placements.Select(p => double.Hypot(p.X - x, p.Z - z)).Append(double.Hypot(NpcX - x, NpcZ - z)).Min();
}
