using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace Ultima.Pages;

[JsonSerializable(typeof(LocalPreferences))]
internal sealed partial class LocalPreferencesJson : JsonSerializerContext;
