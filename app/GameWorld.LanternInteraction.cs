using System.Text.Json.Nodes;
using Ultima.Models.Core;

namespace Ultima.Server;

sealed partial class GameWorld
{
    // The client offers the switch within 2 m. Allow half a metre for pose latency.
    const double LanternInteractionReach = 2.5;

    (int, JsonObject) InteractWithLantern(Character player, string uid, double now)
    {
        if (uid.Length == 0) return (400, J.Err("uid_required"));
        var placement = _placements.FirstOrDefault(p => p.Uid == uid && p.AssetId == LanternPlacementModel.AssetId);
        if (placement is null) return (404, J.Err("lantern_not_found"));
        if (Dist(player, placement.X, placement.Z) > LanternInteractionReach) return (409, J.Err("too_far"));

        var lightEnabled = LanternPlacementModel.LightEnabled;
        var current = placement.Parameters?[lightEnabled.Key];
        var enabled = (J.TryFloat(current, out var value) ? value : lightEnabled.Default) == 0;
        var patch = new JsonObject { [lightEnabled.Key] = enabled ? 1d : 0d };
        if (ReadGardenParameters(placement.AssetId, patch, placement.Parameters) is not { } parameters)
            return (409, J.Err("invalid_model_parameters"));

        var change = new JsonObject { ["kind"] = "customize", ["uid"] = uid, ["parameters"] = parameters };
        var revision = RecordGardenChanges(player, [change], now);
        return (200, new JsonObject { ["ok"] = true, ["lightEnabled"] = enabled, ["revision"] = revision });
    }
}
