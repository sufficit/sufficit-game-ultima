using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class DialogLog
{
    private sealed record Context(string Api, string? Endpoint, bool Enabled, int? IntervalMs, int? BatchSize, int? MaxQueue);
}
