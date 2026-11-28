using System.Text.Json.Serialization;

namespace Ultima.Browser;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(AnimationCollectionTarget))]
internal sealed partial class AnimationTargetJson : JsonSerializerContext;
