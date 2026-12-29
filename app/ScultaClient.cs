using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>
/// Builds GLB files through the Sculta MCP server over stdio. ULTIMA_SCULTA_MCP holds the path of
/// sculta-mcp.mjs (package sculta-3d); without it the Guardian does not offer model creation.
/// Each build uses its own process and temporary folder, the only folder Sculta may write to.
/// </summary>
sealed class ScultaClient(string script, ILogger log)
{
    private static readonly TimeSpan BuildTimeout = TimeSpan.FromSeconds(20);

    internal static ScultaClient? FromEnvironment(ILogger log)
    {
        var script = (Environment.GetEnvironmentVariable("ULTIMA_SCULTA_MCP") ?? "").Trim();
        if (script.Length == 0) return null;
        if (File.Exists(script)) return new ScultaClient(Path.GetFullPath(script), log);
        log.LogWarning("ULTIMA_SCULTA_MCP does not point to a file: {Script}", script);
        return null;
    }

    /// <summary>Returns the GLB bytes, or null when Sculta fails or exceeds the time limit.</summary>
    internal async Task<byte[]?> BuildAsync(string code, CancellationToken cancellation)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(BuildTimeout);
        var folder = Directory.CreateTempSubdirectory("ultima-sculta-").FullName;
        Process? process = null;
        try
        {
            var start = new ProcessStartInfo("node")
            {
                WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
            };
            start.ArgumentList.Add(script);
            start.ArgumentList.Add("--root");
            start.ArgumentList.Add(folder);
            process = Process.Start(start) ?? throw new IOException("node did not start");
            process.ErrorDataReceived += (_, _) => { };
            process.BeginErrorReadLine();

            await CallAsync(process, 1, "initialize", new JsonObject
            {
                ["protocolVersion"] = "2024-11-05", ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = "ultima-server", ["version"] = "1" },
            }, limit.Token);
            await SendAsync(process, new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized" }, limit.Token);
            var result = await CallAsync(process, 2, "tools/call", new JsonObject
            {
                ["name"] = "eval",
                ["arguments"] = new JsonObject
                {
                    ["code"] = code, ["scene"] = true, ["strict"] = true, ["out"] = new JsonArray("model.glb"),
                },
            }, limit.Token);
            var file = Path.Combine(folder, "model.glb");
            if (result["isError"] is JsonValue flag && flag.TryGetValue<bool>(out var failed) && failed || !File.Exists(file))
            {
                log.LogWarning("Sculta rejected a model: {Result}", J.Cut(result.ToJsonString(), 400));
                return null;
            }
            return await File.ReadAllBytesAsync(file, limit.Token);
        }
        catch (Exception ex) when (!cancellation.IsCancellationRequested &&
            ex is IOException or OperationCanceledException or System.ComponentModel.Win32Exception or
                System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            log.LogWarning("Sculta is unavailable: {Message}", ex.Message);
            return null;
        }
        finally
        {
            if (process is not null)
            {
                try
                {
                    if (!process.HasExited) process.Kill(entireProcessTree: true);
                    process.WaitForExit(2000);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
                process.Dispose();
            }
            try { Directory.Delete(folder, recursive: true); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static async Task<JsonObject> CallAsync(Process process, int id, string method, JsonObject parameters, CancellationToken token)
    {
        await SendAsync(process, new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = method, ["params"] = parameters }, token);
        while (await process.StandardOutput.ReadLineAsync(token) is { } line)
        {
            if (JsonNode.Parse(line) is not JsonObject message ||
                message["id"] is not JsonValue answer || !answer.TryGetValue<int>(out var number) || number != id) continue;
            return message["result"] as JsonObject ?? throw new IOException("MCP error: " + J.Cut(line, 300));
        }
        throw new IOException("The MCP server closed the connection.");
    }

    private static async Task SendAsync(Process process, JsonObject message, CancellationToken token)
    {
        await process.StandardInput.WriteAsync((message.ToJsonString() + "\n").AsMemory(), token);
        await process.StandardInput.FlushAsync(token);
    }
}
