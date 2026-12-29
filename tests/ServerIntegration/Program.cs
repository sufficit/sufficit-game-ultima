// Testes de integração do servidor Ultima (ASP.NET Core): sobem o build Release em um
// Uso: dotnet run --project tests/ServerIntegration -c Release -- [world] [assets] [garden] [diagnostics]
// O servidor precisa estar compilado: dotnet build app/UltimaServer.csproj -c Release
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Kit;
using static IntegrationScenarios;

// "provider" only serves the simulated AI, for a browser scenario's API: it prints the settings and waits to be stopped.
if (args is ["provider"])
{
    using var provider = new Provider();
    foreach (var (name, value) in provider.Settings) Console.WriteLine($"{name}={value}");
    Console.WriteLine("ready");
    await Task.Delay(Timeout.Infinite);
}

var wanted = args.ToHashSet(StringComparer.OrdinalIgnoreCase);
string[] scenarios = ["world", "assets", "garden", "diagnostics", "office", "character-profile", "guardian-telemetry", "guardian-models", "base-garden", "performance"];
if (wanted.Any(name => !scenarios.Contains(name)))
{
    Console.Error.WriteLine($"Cenários disponíveis: {string.Join(", ", scenarios)}.");
    return 2;
}

var root = AppContext.BaseDirectory;
while (root is not null && !File.Exists(Path.Combine(root, "app/UltimaServer.csproj")))
    root = Path.GetDirectoryName(root);
var server = Path.Combine(root ?? "", "app/bin/Release/net10.0/UltimaServer.dll");
if (!File.Exists(server))
{
    Console.Error.WriteLine("Compile o servidor antes: dotnet build app/UltimaServer.csproj -c Release");
    return 2;
}

using var harness = new Harness(server);
try
{
    foreach (var scenario in scenarios.Where(name => wanted.Count == 0 || wanted.Contains(name)))
    {
        var clock = Stopwatch.StartNew();
        switch (scenario)
        {
            case "world": await World(harness, root!); break;
            case "assets": await Assets(harness, root!); break;
            case "garden": await Garden(harness, root!); break;
            case "character-profile": await CharacterProfileIntegration.RunAsync(harness); break;
            case "office": await OfficeIntegration.RunAsync(harness); break;
            case "guardian-telemetry": await GuardianTelemetryIntegration.RunAsync(harness); break;
            case "guardian-models": await GuardianModelIntegration.RunAsync(harness); break;
            case "base-garden": await BaseGardenIntegration.RunAsync(harness, root!); break;
            case "performance": await PerformanceIntegration.RunAsync(harness); break;
            default: await Diagnostics(harness, root!); break;
        }
        Console.WriteLine($"OK {scenario} ({clock.ElapsedMilliseconds} ms)");
    }
    return 0;
}
catch (Failure failure)
{
    Console.Error.WriteLine("FALHOU: " + failure.Message);
    return 1;
}
catch (Exception error)
{
    Console.Error.WriteLine("FALHOU (exceção): " + error.Message);
    return 1;
}
