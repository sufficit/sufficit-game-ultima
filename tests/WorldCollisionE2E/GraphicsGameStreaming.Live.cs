using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GraphicsGameStreaming
{
    // Another player sculpts next to their character; the page's live session must hand the edit to the scene.
    private static async Task CheckLiveEditAsync(IPage page, Uri api)
    {
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("edits").GetInt32() >= 1,
            "the live session painted the first map", 30_000);
        var before = (await StatsAsync(page)).GetProperty("edits").GetInt32();
        using var http = new HttpClient { BaseAddress = api };
        // The server reads a sized JSON body, so the payloads are sent as plain strings rather than streamed.
        static StringContent Body(object value) => new(JsonSerializer.Serialize(value), System.Text.Encoding.UTF8, "application/json");
        var joined = await http.PostAsync("/v1/game/sessions", Body(new { name = "graphics-editor", playerUuid = Guid.NewGuid().ToString() }));
        var session = await joined.Content.ReadFromJsonAsync<JsonElement>();
        Check(joined.IsSuccessStatusCode && session.TryGetProperty("character", out _), "a second player joins", session.ToString());
        var character = session.GetProperty("character");
        using var command = new HttpRequestMessage(HttpMethod.Post, "/v1/game/command")
        {
            Content = Body(new
            {
                action = "sculpt", x = character.GetProperty("x").GetDouble() + 1, z = character.GetProperty("z").GetDouble(), r = 2, dh = -1
            })
        };
        command.Headers.Add("X-Game-Token", session.GetProperty("token").GetString());
        var response = await http.SendAsync(command);
        Check(response.IsSuccessStatusCode, "the server accepted the sculpt", await response.Content.ReadAsStringAsync());
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("edits").GetInt32() > before,
            "the Graphics scene applied the live edit", 30_000);
    }
}
