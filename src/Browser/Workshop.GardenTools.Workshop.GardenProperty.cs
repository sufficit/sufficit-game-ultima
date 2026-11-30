using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    internal sealed record GardenProperty(string Asset, string Key, string Model, string? Label, string? Unit)
    {
        internal string Id => Asset + "/" + Key;
    }
}
