using System.Text.Json.Nodes;
using static Kit;

internal static class PerformanceIntegration
{
    private const string Route = "/v1/analytics/performance";

    private static JsonObject Report(string build, double fps) => new()
    {
        ["build"] = build, ["session"] = new string('a', 32), ["adapter"] = "intel gen-9", ["fps"] = fps, ["gpuMs"] = 28.3,
        ["passes"] = new JsonObject { ["output"] = 16.8, ["<script>"] = 1 },
        ["playerUuid"] = "private", ["token"] = "private",
    };

    internal static async Task RunAsync(Harness harness)
    {
        var data = harness.TempDir();
        using (var server = await harness.Boot(data))
        {
            await harness.Json(server.Url, Route, Report("invalid", 33), expect: 400);
            var unmeasured = Report("88cdde8", 33);
            unmeasured.Remove("fps");
            await harness.Json(server.Url, Route, unmeasured, expect: 400);
            var large = Report("88cdde8", 33);
            large["adapter"] = new string('x', 5000);
            await harness.Json(server.Url, Route, large, expect: 413);
            await harness.Json(server.Url, Route, Report("88cdde8", 27.5), expect: 201);
            await harness.Json(server.Url, Route, Report("99cdde8", 33), expect: 201);
        }

        using (var server = await harness.Boot(data))
        {
            var all = await harness.Json(server.Url, Route);
            var newest = Obj(((JsonArray)all["reports"]!)[0]);
            Check(Num(all["count"]) == 2 && Num(newest["fps"]) == 33, "Reports survive a restart, newest first", all);
            Check(Num(Obj(newest["passes"])["output"]) == 16.8 && Obj(newest["passes"]).Count == 1,
                "Pass times are kept and odd names dropped", newest);
            Check(!all.ToJsonString().Contains("private", StringComparison.Ordinal), "Unknown fields are not stored", all);
            var one = await harness.Json(server.Url, Route + "?build=88cd");
            Check(Num(one["count"]) == 1, "The build filter accepts a prefix", one);
            // The limit counts by minute: enough reports pass it even when the minute turns halfway.
            var limited = false;
            for (var i = 0; i < 13 && !limited; i++)
                limited = await Refused(server.Url);
            Check(limited, "A client is limited per minute");
        }

        async Task<bool> Refused(Uri url)
        {
            using var http = new HttpClient();
            using var content = new StringContent(Report("88cdde8", 30).ToJsonString(), System.Text.Encoding.UTF8, "application/json");
            using var response = await http.PostAsync(new Uri(url, Route), content);
            return (int)response.StatusCode == 429;
        }
    }
}
