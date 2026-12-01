using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Browser;

/// <summary>Source-generated JSON for the world payloads the live session hands to views.</summary>
[JsonSerializable(typeof(JsonElement[]))]
[JsonSerializable(typeof(RemoteUpdate[]))]
internal sealed partial class LiveJson : JsonSerializerContext;
