using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;
using Ultima.Terrain;

namespace Ultima.Environments;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EnvironmentCatalog))]
[JsonSerializable(typeof(SceneSettings))]
[JsonSerializable(typeof(WorldMechanics))]
[JsonSerializable(typeof(TerrainSettings))]
[JsonSerializable(typeof(ContentSettings))]
internal sealed partial class EnvironmentJson : JsonSerializerContext;
