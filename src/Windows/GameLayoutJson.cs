using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Windows;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(GameLayout))]
internal sealed partial class GameLayoutJson : JsonSerializerContext;
