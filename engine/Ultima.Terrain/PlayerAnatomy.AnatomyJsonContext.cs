using System.Text.Json.Serialization;

using Ultima.Models.Core;

namespace Ultima.Terrain;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AnatomyJoint[]))]
internal partial class AnatomyJsonContext : JsonSerializerContext;
