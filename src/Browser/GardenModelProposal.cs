using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

internal sealed record GardenModelProposal(JsonElement Arguments, string Preview, bool IsPlan = false);
