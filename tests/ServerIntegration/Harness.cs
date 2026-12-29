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

/// <summary>Sobe o servidor Release como processo externo em portas dinâmicas e faz as chamadas.</summary>
sealed class Harness(string server) : IDisposable
{
    readonly List<Server> _servers = [];
    readonly List<string> _dirs = [];
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(5) };

    public string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ultima-server-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        _dirs.Add(dir);
        return dir;
    }

    public async Task<Server> Boot(string dataDir, Dictionary<string, string?>? settings = null)
    {
        var start = new ProcessStartInfo("dotnet", $"\"{server}\"")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
        };
        start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        start.Environment["ULTIMA_DATA_DIR"] = dataDir;
        start.Environment["MESHY_API_KEY"] = "";
        start.Environment["ULTIMA_BASE_GARDEN"] = "off";
        foreach (var (key, value) in settings ?? []) start.Environment[key] = value;

        var output = new StringBuilder();
        var process = Process.Start(start) ?? throw new Failure("dotnet não iniciou o servidor");
        void Collect(object sender, DataReceivedEventArgs e) { if (e.Data is not null) lock (output) output.AppendLine(e.Data); }
        process.OutputDataReceived += Collect;
        process.ErrorDataReceived += Collect;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        var instance = new Server(process);
        _servers.Add(instance);
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            string text;
            lock (output) text = output.ToString();
            var match = Regex.Match(text, @"Now listening on: (http://127\.0\.0\.1:\d+)");
            if (match.Success)
            {
                instance.Url = new Uri(match.Groups[1].Value);
                return instance;
            }
            if (process.HasExited) break;
            await Task.Delay(25);
        }
        instance.Dispose();
        string tail;
        lock (output) tail = output.ToString();
        throw new Failure("servidor não escutou: " + tail[..Math.Min(tail.Length, 2000)]);
    }

    public Task<JsonObject> Json(Uri url, string path, JsonNode? payload = null, string? token = null, int expect = 200) =>
        Send(url, path, payload is null ? null : new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json"), token, expect);

    public Task<JsonObject> Binary(Uri url, string path, byte[] payload, string? token = null, int expect = 200)
    {
        var content = new ByteArrayContent(payload);
        content.Headers.ContentType = new MediaTypeHeaderValue("model/gltf-binary");
        return Send(url, path, content, token, expect);
    }

    async Task<JsonObject> Send(Uri url, string path, HttpContent? content, string? token, int expect)
    {
        using var request = new HttpRequestMessage(content is null ? HttpMethod.Get : HttpMethod.Post, new Uri(url, path));
        if (content is not null) request.Content = content;
        if (token is not null) request.Headers.Add("X-Game-Token", token);
        using var response = await _http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        var body = JsonNode.Parse(text) as JsonObject;
        if ((int)response.StatusCode != expect || body is null)
            throw new Failure($"{path} respondeu {(int)response.StatusCode} (esperado {expect}): {text[..Math.Min(text.Length, 400)]}");
        return body;
    }

    public void Dispose()
    {
        foreach (var instance in _servers) instance.Dispose();
        foreach (var dir in _dirs)
        {
            try { Directory.Delete(dir, recursive: true); }
            catch (Exception) { /* temporário do sistema */ }
        }
    }
}
