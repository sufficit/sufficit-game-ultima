using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private sealed class WorkshopException(HttpStatusCode status, string? code) : HttpRequestException($"HTTP {(int)status}", null, status)
    {
        public string? Code => code;
    }
}
