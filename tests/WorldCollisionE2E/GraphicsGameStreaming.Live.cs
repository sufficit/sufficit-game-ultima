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
        // The other player joins the shared world and appears in the scene.
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("remotes").GetInt32() >= 1,
            "the Graphics scene shows the other player", 30_000);
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("labels").GetInt32() >= 1,
            "the other player has a name label", 30_000);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_LABEL") is { Length: > 0 } labelCapture)
        {
            await page.WaitForTimeoutAsync(1500);
            await page.ScreenshotAsync(new() { Path = labelCapture });
        }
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

        // Water painted by the other player becomes a water surface of the scene.
        using var paint = new HttpRequestMessage(HttpMethod.Post, "/v1/game/command")
        {
            Content = Body(new { action = "paint", x = character.GetProperty("x").GetDouble() - 2, z = character.GetProperty("z").GetDouble() - 3, r = 2, mat = "water" })
        };
        paint.Headers.Add("X-Game-Token", session.GetProperty("token").GetString());
        var painted = await http.SendAsync(paint);
        Check(painted.IsSuccessStatusCode, "the server accepted the water paint", await painted.Content.ReadAsStringAsync());
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("water").GetInt32() >= 1,
            "the Graphics scene drew the painted water", 30_000);

        // A catalog asset planted by the other player appears as a placement of the scene.
        using var place = new HttpRequestMessage(HttpMethod.Post, "/v1/game/command")
        {
            Content = Body(new { action = "place", asset = "rock.boulder2", x = character.GetProperty("x").GetDouble() + 3,
                z = character.GetProperty("z").GetDouble() + 3, rot = .7 })
        };
        place.Headers.Add("X-Game-Token", session.GetProperty("token").GetString());
        var placed = await http.SendAsync(place);
        Check(placed.IsSuccessStatusCode, "the server accepted the placement", await placed.Content.ReadAsStringAsync());
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("placements").GetInt32() >= 1,
            "the Graphics scene drew the placed catalog asset", 30_000);
        // A garden lantern without a sensor shines as soon as it is placed.
        using var lantern = new HttpRequestMessage(HttpMethod.Post, "/v1/game/command")
        {
            Content = Body(new { action = "place", asset = "prop.lantern", x = character.GetProperty("x").GetDouble() - 3,
                z = character.GetProperty("z").GetDouble() + 3 })
        };
        lantern.Headers.Add("X-Game-Token", session.GetProperty("token").GetString());
        var lamp = await http.SendAsync(lantern);
        Check(lamp.IsSuccessStatusCode, "the server accepted the lantern", await lamp.Content.ReadAsStringAsync());
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("litLanterns").GetInt32() >= 1,
            "the Graphics scene lit the placed lantern", 30_000);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_PLACEMENT") is { Length: > 0 } capture)
            await page.ScreenshotAsync(new() { Path = capture });

        // The other player leaves, so later scenarios on the same server do not meet this body.
        using var leave = new HttpRequestMessage(HttpMethod.Post, "/v1/game/leave") { Content = Body(new { }) };
        leave.Headers.Add("X-Game-Token", session.GetProperty("token").GetString());
        await http.SendAsync(leave);
    }
}
