using System.Text.Json.Serialization;
using Ultima.Models.Core;

namespace Ultima.Terrain;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ActionClip))]
internal sealed partial class PlayerActionJson : JsonSerializerContext;
