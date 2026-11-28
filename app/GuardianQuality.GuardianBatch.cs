using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Telemetry;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GuardianBatch(GuardianEvent[] Events);
