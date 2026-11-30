using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class GameWorld
{
    private const int GardenToolReceiptLimit = 256;
    private readonly Dictionary<(string Owner, Guid Id), (string Kind, JsonNode? Arguments, JsonObject Result)> _gardenToolReceipts = new();
    private readonly Queue<(string Owner, Guid Id)> _gardenToolReceiptOrder = new();

    internal (int, JsonObject) ConfirmGardenPlan(string? token, JsonObject request)
    {
        lock (_lock)
        {
            if (GardenToolAccess(token) is { } denied) return denied;
            if (!ReadGardenOperationId(request, out var operationId)) return (400, J.Err("invalid_garden_operation_id"));
            var actions = request["actions"];
            return ReplayGardenOperation(Session(token)!, operationId, "edits", actions,
                () => GardenEdit(token, actions, requireGuardian: true));
        }
    }

    internal (int, JsonObject) ReadGardenReceipt(string? token, string operation)
    {
        lock (_lock)
        {
            if (Session(token) is not { } character) return (401, J.Err("invalid_token"));
            if (!Guid.TryParse(operation, out var id) || id == Guid.Empty)
                return (400, J.Err("invalid_garden_operation_id"));
            if (!_gardenToolReceipts.TryGetValue((character.EditOwner, id), out var receipt))
                return (404, J.Err("garden_receipt_not_found"));
            var result = (JsonObject)receipt.Result.DeepClone();
            result["map"] = MapPublic();
            return (200, result);
        }
    }

    private static bool ReadGardenOperationId(JsonObject request, out Guid id) =>
        Guid.TryParse(J.Str(request["operationId"]), out id) && id != Guid.Empty;

    // Called under the world lock, shared with validation and application of the edit.
    private (int, JsonObject) ReplayGardenOperation(Character character, Guid operationId, string kind,
        JsonNode? arguments, Func<(int, JsonObject)> apply)
    {
        var key = (character.EditOwner, operationId);
        if (_gardenToolReceipts.TryGetValue(key, out var receipt))
        {
            if (kind != receipt.Kind || !JsonNode.DeepEquals(arguments, receipt.Arguments))
                return (409, J.Err("garden_operation_conflict"));

            var replay = (JsonObject)receipt.Result.DeepClone();
            replay["map"] = MapPublic();
            return (200, replay);
        }

        var (status, result) = apply();
        if (status != 200) return (status, result);

        var stored = (JsonObject)result.DeepClone();
        stored.Remove("map");
        _gardenToolReceipts.Add(key, (kind, arguments?.DeepClone(), stored));
        _gardenToolReceiptOrder.Enqueue(key);
        if (_gardenToolReceiptOrder.Count > GardenToolReceiptLimit)
            _gardenToolReceipts.Remove(_gardenToolReceiptOrder.Dequeue());
        return (status, result);
    }
}
