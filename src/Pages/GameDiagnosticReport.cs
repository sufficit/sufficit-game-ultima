using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Pages;

internal sealed record GameDiagnosticReport(string Build, string Renderer, string Description,
    EngineDiagnostic Gpu, EngineDiagnostic Cpu, string PlayerUuid);
