using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class BrowserServicesFixture
{
    internal sealed record DialogEntry(string Id, long T, string Npc, string Player, string Reply, string Model, string Source, int Ms);
}
