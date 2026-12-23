using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;

namespace Ultima.Pages;

[JsonSerializable(typeof(LocalPreferences))]
[JsonSerializable(typeof(Ultima.Missions.GardenMission))]
[JsonSerializable(typeof(Dictionary<string, int>))]
internal sealed partial class LocalPreferencesJson : JsonSerializerContext;
