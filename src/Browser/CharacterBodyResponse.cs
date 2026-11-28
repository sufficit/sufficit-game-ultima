using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;
using Ultima.Models.Core;

namespace Ultima.Browser;

internal sealed record CharacterBodyResponse(HumanoidProfile? Profile);
