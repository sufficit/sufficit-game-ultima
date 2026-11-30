using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(InferenceRequest))]
[JsonSerializable(typeof(ConversationSnapshot))]
[JsonSerializable(typeof(GardenTurnRecovery))]
internal sealed partial class GuardianGeniusJson : JsonSerializerContext;
