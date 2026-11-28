using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Telemetry;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(GuardianBatch))]
[JsonSerializable(typeof(GuardianReceipt))]
internal partial class GuardianTelemetryJson : JsonSerializerContext;
