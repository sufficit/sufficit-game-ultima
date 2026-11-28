using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class BrowserServicesFixture
{
    internal sealed record Command(string Action, double? Yaw, double? R, string? Token);
}
