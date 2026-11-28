using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Telemetry;

/// <summary>Elapsed milliseconds measure the turn or apply operation independently.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GuardianEvent(string Id, string Build, string Engine, string Model, string Outcome, long ElapsedMs, string? PlayerUuid = null);
