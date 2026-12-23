using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>
/// Frame timing reports the game sends by itself, for tuning the renderer on real graphics cards. A report holds
/// measurements only: every field is copied from an allow-list, and neither the player nor the address is stored.
/// Reports live in <c>performance-reports.jsonl</c> with one previous generation.
/// </summary>
sealed class PerformanceReports(string dataDir, ILogger log)
{
    internal const string Route = "/v1/analytics/performance";
    const int MaxBody = 4096;
    const int MaxBytes = 2 * 1024 * 1024;
    const int MaxPerClient = 6;
    const int MaxPerMinute = 240;
    const int MaxList = 200;

    // Milliseconds, frames per second, ratios and counts; anything else in the body is dropped.
    static readonly string[] Numbers =
    [
        "fps", "pageFps", "minFps", "csharpMs", "maxCsharpMs", "encodeMs", "gpuMs", "width", "height", "ratio",
        "pixelRatio", "draws", "chunks", "grass", "lawn", "placements", "uptimeS", "samples",
    ];

    readonly string _path = Path.Combine(dataDir, "performance-reports.jsonl");
    readonly object _gate = new();
    readonly Dictionary<string, int> _byIp = new(StringComparer.Ordinal);
    long _minute;
    int _total;

    internal async Task HandleAsync(HttpContext context)
    {
        var request = context.Request;
        var headers = context.Response.Headers;
        headers.CacheControl = "no-store";
        headers.AccessControlAllowOrigin = "*";
        headers.AccessControlAllowHeaders = "Content-Type";
        headers.AccessControlAllowMethods = "GET, POST, OPTIONS";
        headers.XContentTypeOptions = "nosniff";
        if (HttpMethods.IsOptions(request.Method)) { context.Response.StatusCode = 204; return; }

        (int Status, JsonObject Body) result;
        if (HttpMethods.IsGet(request.Method))
            result = List(request.Query["build"].ToString(), request.Query["session"].ToString(),
                int.TryParse(request.Query["limit"].ToString(), out var limit) ? limit : 50);
        else if (!HttpMethods.IsPost(request.Method)) result = (405, J.Err("method_not_allowed"));
        else if (request.ContentLength is null or <= 0) result = (400, J.Err("bad_request"));
        else if (request.ContentLength > MaxBody) result = (413, J.Err("report_too_large"));
        else
        {
            JsonObject? data = null;
            try { data = await JsonNode.ParseAsync(request.Body, cancellationToken: context.RequestAborted) as JsonObject; }
            catch (JsonException) { }
            var forwarded = request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim();
            var ip = J.Cut(forwarded.Length > 0 ? forwarded : context.Connection.RemoteIpAddress?.ToString() ?? "", 45);
            result = data is null ? (400, J.Err("bad_request")) : Post(ip, data);
        }

        context.Response.StatusCode = result.Status;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(result.Body.ToJsonString(J.Opts), context.RequestAborted);
    }

    (int Status, JsonObject Body) Post(string ip, JsonObject data)
    {
        var build = Text(data["build"], 65);
        if (build.Length is < 7 or > 64 || !build.All(char.IsAsciiHexDigit)) return (400, J.Err("invalid_build"));
        var session = Text(data["session"], 33);
        if (session.Length != 32 || !session.All(char.IsAsciiHexDigit)) return (400, J.Err("invalid_session"));
        if (Number(data["fps"]) is null) return (400, J.Err("invalid_measurement"));

        var now = DateTimeOffset.UtcNow;
        var entry = new JsonObject
        {
            ["at"] = now.ToString("O"), ["build"] = build, ["session"] = session,
            ["adapter"] = Text(data["adapter"], 120), ["shadows"] = Text(data["shadows"], 5) == "true",
        };
        foreach (var name in Numbers) entry[name] = Number(data[name]) is { } value ? JsonValue.Create(value) : null;
        var passes = new JsonObject();
        if (data["passes"] is JsonObject measured)
            foreach (var (name, node) in measured.Take(24))
                if (name.Length is > 0 and <= 32 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or ' ') &&
                    Number(node) is { } ms)
                    passes[name] = ms;
        entry["passes"] = passes;

        lock (_gate)
        {
            var minute = now.ToUnixTimeSeconds() / 60;
            if (minute != _minute)
            {
                _minute = minute;
                _byIp.Clear();
                _total = 0;
            }
            var count = _byIp.GetValueOrDefault(ip);
            if (count >= MaxPerClient || _total >= MaxPerMinute) return (429, J.Err("rate_limited"));
            _byIp[ip] = count + 1;
            _total++;
            try
            {
                if (File.Exists(_path) && new FileInfo(_path).Length >= MaxBytes)
                    File.Move(_path, _path + ".previous", overwrite: true);
                File.AppendAllText(_path, entry.ToJsonString(J.Opts) + "\n");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Unavailable(ex); }
        }
        return (201, new JsonObject { ["ok"] = true });
    }

    /// <summary>The newest reports first, optionally of one build (a prefix is enough) or one page session.</summary>
    (int Status, JsonObject Body) List(string build, string session, int limit)
    {
        var lines = new List<string>();
        try
        {
            lock (_gate)
                foreach (var file in new[] { _path + ".previous", _path })
                    if (File.Exists(file)) lines.AddRange(File.ReadAllLines(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return Unavailable(ex); }

        limit = Math.Clamp(limit, 1, MaxList);
        var reports = new JsonArray();
        for (var i = lines.Count - 1; i >= 0 && reports.Count < limit; i--)
        {
            JsonObject? entry;
            // A line cut short by a full disk or a restart does not hide the others.
            try { entry = JsonNode.Parse(lines[i]) as JsonObject; }
            catch (JsonException) { continue; }
            if (entry is null || !J.Str(entry["build"]).StartsWith(build, StringComparison.OrdinalIgnoreCase) ||
                (session.Length > 0 && J.Str(entry["session"]) != session)) continue;
            reports.Add((JsonNode)entry);
        }
        return (200, new JsonObject { ["retained"] = lines.Count, ["count"] = reports.Count, ["reports"] = reports });
    }

    (int, JsonObject) Unavailable(Exception ex)
    {
        log.LogWarning("Performance report storage unavailable: {Type}", ex.GetType().Name);
        return (503, J.Err("performance_storage_unavailable"));
    }

    static double? Number(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue<double>(out var number) &&
        double.IsFinite(number) ? Math.Round(Math.Clamp(number, 0, 1_000_000), 3) : null;

    static string Text(JsonNode? node, int length) =>
        node is JsonValue value ? new([.. value.ToString().Where(c => !char.IsControl(c)).Take(length)]) : "";
}
