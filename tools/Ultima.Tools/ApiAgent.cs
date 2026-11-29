using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal static class ApiAgent
{
    internal static async Task<int> RunAsync(Options options, CancellationToken cancellation)
    {
        var api = options.Get("api", "http://127.0.0.1:8123");
        var name = options.Get("name", options.Get("nome", "Agente"));
        var seconds = options.Int("seconds", 0);
        options.Validate();
        if (seconds < 0) throw new ArgumentException("--seconds must be non-negative.");
        using var http = new HttpClient { BaseAddress = new Uri(api.TrimEnd('/') + "/"), Timeout = TimeSpan.FromSeconds(30) };
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        if (seconds > 0) deadline.CancelAfter(TimeSpan.FromSeconds(seconds));
        var token = deadline.Token;
        var session = await RequestAsync(http, "sessions", new { name }, cancellation);
        http.DefaultRequestHeaders.Add("X-Game-Token", session["token"]!.GetValue<string>());
        try
        {
            Console.WriteLine($"[agent] joined as {session["character"]!["name"]}");
            var npc = session["world"]!["npc"]!;
            await ArriveAsync(http, npc["x"]!.GetValue<double>(), npc["z"]!.GetValue<double>() + 2.5, token);
            var reply = await RequestAsync(http, "command",
                new { action = "say", text = "Olá! Quem é você e o que guarda este jardim?" }, token);
            if (reply["npcReply"] is { } line) Console.WriteLine(line);
            for (var cx = 1; cx <= 3; cx++)
                await RequestAsync(http, "command", new { action = "queue", cx, cz = -3 }, token);

            var since = session["eventsFrom"]?.GetValue<long>() ?? 0;
            while (!token.IsCancellationRequested)
            {
                var batch = await RequestAsync(http, $"events?since={since}&wait=15", null, token);
                foreach (var gameEvent in batch["events"]!.AsArray())
                {
                    Console.WriteLine(gameEvent!.ToJsonString());
                    since = Math.Max(since, gameEvent["seq"]!.GetValue<long>());
                }
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellation.IsCancellationRequested) { }
        finally
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await RequestAsync(http, "leave", new { }, cleanup.Token);
        }
        return 0;
    }

    private static async Task ArriveAsync(HttpClient http, double x, double z, CancellationToken token)
    {
        await RequestAsync(http, "command", new { action = "moveto", x, z }, token);
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromMinutes(1))
        {
            var me = (await RequestAsync(http, "state", null, token))["me"]!;
            if (!me["moving"]!.GetValue<bool>() &&
                Math.Abs(me["x"]!.GetValue<double>() - x) < .8 && Math.Abs(me["z"]!.GetValue<double>() - z) < .8)
                return;
            await Task.Delay(700, token);
        }
        throw new TimeoutException("The player did not reach the NPC.");
    }

    private static async Task<JsonNode> RequestAsync(HttpClient http, string path, object? body, CancellationToken token)
    {
        var url = "v1/game/" + path;
        using var content = body is null ? null : GameJson.Body(body);
        using var response = content is null ? await http.GetAsync(url, token) : await http.PostAsync(url, content, token);
        var payload = await response.Content.ReadAsStringAsync(token);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{path}: HTTP {(int)response.StatusCode} {payload}", null, response.StatusCode);
        return JsonNode.Parse(payload.Length == 0 ? "{}" : payload)!;
    }
}
