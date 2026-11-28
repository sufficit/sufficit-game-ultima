using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed record DialogTurn(string Id, long T, string Npc, string Player, string Reply, string Source, string Model, int Ms, string? PlayerUuid = null);
