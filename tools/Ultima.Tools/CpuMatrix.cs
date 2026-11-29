using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ultima.Tools;

internal static class CpuMatrix
{
    private const string Version = "3.13.0";
    private const string Runtime = "https://cdn.jsdelivr.net/npm/@wllama/wllama@" + Version + "/esm/";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    internal static async Task<int> RunAsync(Options options, CancellationToken cancellation)
    {
        var site = options.Get("site", "src/bin/Release/net10.0/publish/wwwroot");
        var server = Path.GetFullPath(options.Get("server", "app/bin/Release/net10.0/UltimaServer.dll"));
        var manifest = options.Get("manifest", "tests/WorldCollisionE2E/cpu-models.json");
        var driver = Path.GetFullPath(options.Get("driver", "tests/WorldCollisionE2E/bin/Release/net10.0/WorldCollisionE2E.dll"));
        var cache = options.Require("cache");
        var output = options.Require("output");
        var mode = options.Get("mode", "worker");
        var chromiumArgs = options.Get("chromium-args", "--use-angle=swiftshader --enable-unsafe-swiftshader");
        options.Validate(0, int.MaxValue);
        if (mode is not ("main" or "worker")) throw new ArgumentException("Mode must be main or worker.");
        var models = JsonNode.Parse(await File.ReadAllTextAsync(manifest, cancellation))!["models"]!.AsObject();
        var keys = options.Arguments.Count == 0 ? models.Select(item => item.Key).ToList() : options.Arguments;
        if (keys.Count == 0 || keys.Distinct().Count() != keys.Count ||
            keys.Any(key => !Regex.IsMatch(key, @"\A[a-z0-9][a-z0-9-]{0,63}\z") || !models.ContainsKey(key)))
            throw new ArgumentException("Select distinct model IDs present in the manifest.");
        foreach (var key in keys) ValidateArtifact(models[key]!["url"]!.GetValue<string>(), models[key]!["sha256"]!.GetValue<string>());
        foreach (var file in new[] { Path.Combine(site, "index.html"), server, driver })
            if (!File.Exists(file)) throw new FileNotFoundException($"Build the client, server and browser tests first. Missing {file}.");

        Directory.CreateDirectory(cache);
        Directory.CreateDirectory(output);
        using var http = new HttpClient();
        await FetchAsync(http, cache, "wllama.mjs", Runtime + "index.min.js",
            "e7f3745ee508c111c22d178d23c52cc74016dd8cec39e4600d87e28d287d7981", cancellation);
        await FetchAsync(http, cache, "wllama.wasm", Runtime + "wasm/wllama.wasm",
            "79ac5be917b71d50571a4f584436a9f6baf6b6e57719d094ed8bd950e9a65780", cancellation);

        await using var web = await LocalSite.StartAsync(site, 0, cancellation);
        await using var files = await LocalSite.StartAsync(cache, 0, cancellation);
        var results = new List<Dictionary<string, object?>>();
        foreach (var key in keys)
        {
            Console.WriteLine($"Running {key}");
            var url = models[key]!["url"]!.GetValue<string>();
            var digest = models[key]!["sha256"]!.GetValue<string>();
            var entry = new Dictionary<string, object?> { ["model"] = key, ["url"] = url, ["sha256"] = digest };
            try
            {
                var artifact = await FetchAsync(http, cache, key + ".gguf", url, digest, cancellation);
                entry["bytes"] = new FileInfo(artifact).Length;
                var env = new Dictionary<string, string>
                {
                    ["ULTIMA_SITE"] = LocalSite.Address(web), ["ULTIMA_TOOL_CACHE"] = LocalSite.Address(files),
                    ["ULTIMA_CPU_TOOL_TRIAL"] = key, ["ULTIMA_MODE"] = mode, ["ULTIMA_CHROMIUM_ARGS"] = chromiumArgs,
                    ["ULTIMA_BUILD"] = ""
                };
                await TrialAsync(server, driver, output, key, entry, env, cancellation);
            }
            catch (Exception error) when (!cancellation.IsCancellationRequested &&
                error is IOException or HttpRequestException or InvalidOperationException or TimeoutException or OperationCanceledException or JsonException)
            {
                entry["status"] = "error";
                entry["error"] = error.Message;
            }
            results.Add(entry);
            await File.WriteAllTextAsync(Path.Combine(output, "results.json"),
                JsonSerializer.Serialize(new { runtime = Version, renderer = mode, models = results }, Json) + "\n", cancellation);
            Console.WriteLine($"{key}: {entry["status"]}");
        }
        return results.Any(entry => Equals(entry["status"], "error")) ? 2 :
            results.Any(entry => !Equals(entry["status"], "qualified")) ? 1 : 0;
    }

    private static async Task TrialAsync(string server, string driver, string output, string key,
        Dictionary<string, object?> entry, Dictionary<string, string> env, CancellationToken cancellation)
    {
        var data = Directory.CreateTempSubdirectory("ultima-cpu-garden-");
        var apiLog = Path.Combine(output, key + ".server.log");
        var testLog = Path.Combine(output, key + ".log");
        try
        {
            var ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var api = ManagedChild.Start(server, apiLog, new Dictionary<string, string>
            {
                ["ASPNETCORE_URLS"] = "http://127.0.0.1:0", ["ULTIMA_DATA_DIR"] = data.FullName,
                ["NPC_SERVER_AI"] = "off", ["MESHY_API_KEY"] = ""
            }, line =>
            {
                var address = Regex.Match(line, @"Now listening on: (http://127\.0\.0\.1:\d+)");
                if (address.Success) ready.TrySetResult(address.Groups[1].Value);
            });
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            deadline.CancelAfter(TimeSpan.FromMinutes(20));
            var end = api.WaitAsync(deadline.Token);
            var startup = ready.Task.WaitAsync(TimeSpan.FromSeconds(30), deadline.Token);
            if (await Task.WhenAny(end, startup) == end)
                throw new InvalidOperationException($"Disposable API exited with {await end}. See {apiLog}.");
            env["ULTIMA_GARDEN_API"] = await startup;
            await using var trial = ManagedChild.Start(driver, testLog, env, null, "guardian-cpu-tools");
            var exitCode = await trial.WaitAsync(deadline.Token);
            var events = File.ReadLines(testLog).Where(line => line.StartsWith("{\"trial\":", StringComparison.Ordinal))
                .Select(line => JsonNode.Parse(line)!).ToArray();
            var verdict = events.FirstOrDefault(item => item["qualified"] is not null)?["qualified"]?.GetValue<bool>();
            var loaded = events.FirstOrDefault(item => item["ready"] is not null)?["ready"]?.GetValue<bool>();
            entry["exitCode"] = exitCode;
            entry["events"] = events;
            entry["status"] = verdict is true && exitCode == 0 ? "qualified" : verdict is false ? "rejected" :
                loaded is false ? "load-failed" : "error";
        }
        finally { data.Delete(recursive: true); }
    }

    private static void ValidateArtifact(string url, string digest)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !Regex.IsMatch(digest, @"\A[a-f0-9]{64}\z"))
            throw new ArgumentException("Artifacts require HTTPS and a lowercase SHA-256 digest.");
    }

    private static async Task<string> FetchAsync(HttpClient http, string cache, string name, string url, string digest,
        CancellationToken cancellation)
    {
        ValidateArtifact(url, digest);
        var path = Path.Combine(cache, name);
        if (File.Exists(path) && await HashAsync(path, cancellation) == digest) return path;
        var pending = path + "." + Guid.NewGuid().ToString("N") + ".partial";
        try
        {
            using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            request.CancelAfter(TimeSpan.FromMinutes(10));
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, request.Token);
            response.EnsureSuccessStatusCode();
            if (response.RequestMessage?.RequestUri?.Scheme != Uri.UriSchemeHttps)
                throw new HttpRequestException("Download redirected away from HTTPS.");
            await using (var file = File.Create(pending))
                await response.Content.CopyToAsync(file, request.Token);
            if (await HashAsync(pending, cancellation) != digest)
                throw new InvalidDataException($"SHA-256 mismatch for {name}.");
            File.Move(pending, path, overwrite: true);
            return path;
        }
        finally { File.Delete(pending); }
    }

    private static async Task<string> HashAsync(string path, CancellationToken cancellation)
    {
        await using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellation));
    }
}
