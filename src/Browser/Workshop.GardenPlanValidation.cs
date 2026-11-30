using System.Text.Json;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    // This checks the API shape before displaying a proposal. The garden API still
    // verifies model IDs, target scope, authorization and numeric ranges on apply.
    private static bool HasGardenActionArguments(JsonElement action)
    {
        if (action.ValueKind != JsonValueKind.Object ||
            !action.TryGetProperty("action", out var name) || name.ValueKind != JsonValueKind.String)
            return false;

        bool Text(string key) => action.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String &&
            !string.IsNullOrWhiteSpace(value.GetString());
        bool Number(string key) => action.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
            value.TryGetDouble(out var number) && double.IsFinite(number);
        bool Position() => Number("x") && Number("z");

        return name.GetString() switch
        {
            "place" => Text("asset") && Position(),
            "customize" => Text("uid") && action.TryGetProperty("parameters", out var parameters) &&
                parameters.ValueKind == JsonValueKind.Object && parameters.EnumerateObject().Any(),
            "remove" => Text("uid"),
            "turn_on" or "turn_off" => Text("uid") && !action.TryGetProperty("parameters", out _),
            "paint" => Text("mat") && Position(),
            "sculpt" => Position() && Number("dh"),
            "path" => Text("mat") && action.TryGetProperty("points", out var points) &&
                points.ValueKind == JsonValueKind.Array && points.GetArrayLength() >= 2,
            _ => false
        };
    }
}
