using System.Text.Json;
using Sufficit.AI.Harness;
using System.Text.Json.Nodes;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private static string GardenRefinementInstructions(JsonElement profile, IEnumerable<GardenProperty> properties,
        JsonObject? scene, string instructions, string heading)
    {
        if (scene is not null)
        {
            // Keep the latest player and instance data in world metres.
            var observation = new JsonObject();
            foreach (var key in new[] { "player", "instances", "more" })
                if (scene.TryGetPropertyValue(key, out var value))
                    observation.Add(key, value?.DeepClone());
            instructions += "\n" + ProfileText(profile, heading) + observation.ToJsonString();
        }
        return instructions + PropertyInstructions(profile, properties);
    }

    private static bool IsIncompletePropertyPlan(IReadOnlyList<ModelToolCall> calls)
    {
        try
        {
            if (calls is not [{ Name: SubmitGardenPlan } call]) return false;
            using var arguments = JsonDocument.Parse(call.Arguments);
            var actions = arguments.RootElement.GetProperty("actions");
            return actions.GetArrayLength() == 1 && actions[0].GetProperty("action").GetString() == "customize";
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return false;
        }
    }
}
