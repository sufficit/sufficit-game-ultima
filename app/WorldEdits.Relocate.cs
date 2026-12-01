using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ultima.Server;

/// <summary>
/// Scenery a player carried somewhere else. The scattered object keeps its deterministic id, so one
/// journal record per id tells every client where it stands now and where it left bare soil.
/// </summary>
sealed partial class GameWorld
{
    const int MaxRelocations = 2000;
    const double RelocateReach = 6, MaxHollowRadius = .3;

    [GeneratedRegex(@"^(scenery|catalog|pine):[A-Za-z0-9._\-]{1,72}:\d{1,6}$")]
    private static partial Regex ScatteredId();

    [GeneratedRegex(@"^[a-z0-9._\-]{1,64}$")]
    private static partial Regex AssetName();

    static bool IsRelocation(JsonObject op, string id) => J.Str(op["kind"]) == "relocate" && J.Str(op["id"]) == id;

    /// <summary>Puts a carried scattered object down: {id, asset, x, y, z, rot, hollow?: {x, y, z, r}}.</summary>
    (int, JsonObject) RelocateCmd(Character ch, JsonObject data, double now)
    {
        var id = J.Str(data["id"]);
        var asset = J.Str(data["asset"]);
        if (!ScatteredId().IsMatch(id) || !AssetName().IsMatch(asset)) return (400, J.Err("id_asset_required"));
        if (!J.TryFloat(data["x"], out var x) || !J.TryFloat(data["z"], out var z) || !InEditBounds(x, z))
            return (400, J.Err("x_z_required"));
        if (!J.TryFloat(data["y"], out var y) || y is < -50 or > 200) return (400, J.Err("y_invalid"));
        var rot = 0.0;
        if (data.ContainsKey("rot") && !J.TryFloat(data["rot"], out rot)) return (400, J.Err("rot_invalid"));
        if (Dist(ch, x, z) > RelocateReach)
            return (400, new JsonObject { ["error"] = "too_far", ["hint"] = "Put the object down next to the character." });

        var previous = _edits.FirstOrDefault(op => IsRelocation(op, id));
        if (previous is null && _edits.Count(op => J.Str(op["kind"]) == "relocate") >= MaxRelocations)
            return (507, J.Err("too_many_relocations"));
        // The bare soil stays where the plant first came out, with the time it was uprooted.
        var hollow = previous?["hollow"]?.DeepClone();
        if (hollow is null && data["hollow"] is JsonObject bare)
        {
            if (!J.TryFloat(bare["x"], out var hx) || !J.TryFloat(bare["z"], out var hz) || !InEditBounds(hx, hz) ||
                !J.TryFloat(bare["y"], out var hy) || hy is < -50 or > 200 ||
                !J.TryFloat(bare["r"], out var radius) || radius is <= 0 or > MaxHollowRadius)
                return (400, J.Err("hollow_invalid"));
            hollow = new JsonObject
            {
                ["x"] = J.R(hx, 3), ["y"] = J.R(hy, 3), ["z"] = J.R(hz, 3), ["r"] = J.R(radius, 3), ["at"] = J.R(now, 3),
            };
        }

        var revision = _revision + 1;
        var op = new JsonObject
        {
            ["kind"] = "relocate", ["id"] = id, ["asset"] = asset, ["x"] = J.R(x, 3), ["y"] = J.R(y, 3), ["z"] = J.R(z, 3),
            ["rot"] = J.R(Math.IEEERemainder(rot, 2 * Math.PI), 4), ["by"] = ch.Name, ["at"] = J.R(now, 3), ["rev"] = revision,
        };
        if (hollow is not null) op["hollow"] = hollow;
        _store.Append("relocate", op);
        if (previous is not null) _edits.Remove(previous);
        _edits.Add(op);
        _revision = revision;
        EmitSurfaceEdit(op);
        return (200, new JsonObject { ["ok"] = true, ["revision"] = revision });
    }
}
