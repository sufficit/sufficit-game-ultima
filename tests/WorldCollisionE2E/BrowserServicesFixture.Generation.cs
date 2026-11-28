using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class BrowserServicesFixture
{
    internal sealed record Generation(string? Token, JsonElement? Body);
}
