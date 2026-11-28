using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Models.Core;

/// <summary>Serialização do descritor (gerada em compilação: segura com trimming no WebAssembly).</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ModelDescriptor))]
[JsonSerializable(typeof(ModelCatalog))]
public sealed partial class ModelJsonContext : JsonSerializerContext
{
    public static string Serialize(ModelDescriptor d) => JsonSerializer.Serialize(d, Default.ModelDescriptor);
}
