using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Pages;

internal sealed record EngineDiagnostic(string State, string? Model, double Progress, double? LastReplyMs);
