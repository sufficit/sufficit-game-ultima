using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The same catalog placements must occupy the same world box in the Babylon.js game and in the Sufficit.Graphics scene
/// (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 4). Needs a loopback server in ULTIMA_API; WebGPU runs on SwiftShader.
/// </summary>
internal static class PlacementParity
{
    internal static readonly string[] DefaultBrowserArgs =
        ["--enable-unsafe-webgpu", "--enable-features=Vulkan", "--use-vulkan=swiftshader", "--use-webgpu-adapter=swiftshader"];

    private static readonly (string Asset, double Dx, double Dz, double Rot, double Scale)[] Placements =
        [("prop.log", 3, 2, .7, 1.3), ("prop.stump", -3, 3, 2.1, 1), ("rock.boulder2", 0, 5, -1, .8)];

    internal static async Task RunAsync(IBrowser browser)
    {
        var api = Environment.GetEnvironmentVariable("ULTIMA_API");
        Check(api is { Length: > 0 }, "placement-parity needs a loopback server in ULTIMA_API");
        await PlantAsync(new Uri(api!));
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var query = "api=" + Uri.EscapeDataString(api!) + "&rede=0&render=main";
        var babylon = await BabylonBoundsAsync(browser, new Uri(site, "?" + query + "&gpu=0"));
        var graphics = await GraphicsBoundsAsync(browser, new Uri(site, "graphics-game?" + query));
        var report = new List<object>();
        var matches = true;
        foreach (var (uid, box) in babylon)
        {
            var other = graphics.GetValueOrDefault(uid);
            var size = Math.Max(box[3] - box[0], box[5] - box[2]);
            // Babylon.js entries carry the instance yaw and quaternion flags after the six bounds.
            var error = other is null ? double.PositiveInfinity : box.Take(6).Zip(other, (a, b) => Math.Abs(a - b)).Max();
            matches &= error <= .05 + size * .03;
            report.Add(new { uid, babylon = box, graphics = other, error });
        }
        Check(babylon.Count == Placements.Length && matches, "placements occupy the same world box in both renderers", report);
        Log(new { scenario = "placement-parity", placements = report });
    }

    private static async Task PlantAsync(Uri api)
    {
        using var http = new HttpClient { BaseAddress = api };
        static StringContent Body(object value) => new(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json");
        var session = await (await http.PostAsync("/v1/game/sessions", Body(new { name = "parity", playerUuid = Guid.NewGuid().ToString() })))
            .Content.ReadFromJsonAsync<JsonElement>();
        var character = session.GetProperty("character");
        double x = character.GetProperty("x").GetDouble(), z = character.GetProperty("z").GetDouble();
        foreach (var (asset, dx, dz, rot, scale) in Placements)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/game/command")
            {
                Content = Body(new { action = "place", asset, x = x + dx, z = z + dz, rot, scale })
            };
            request.Headers.Add("X-Game-Token", session.GetProperty("token").GetString());
            var response = await http.SendAsync(request);
            Check(response.IsSuccessStatusCode, "the server accepted " + asset, await response.Content.ReadAsStringAsync());
        }
    }

    private static async Task<Dictionary<string, double[]>> BabylonBoundsAsync(IBrowser browser, Uri url)
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync(url.AbsoluteUri);
        Dictionary<string, double[]>? bounds = null;
        await WaitAsync(async () => (bounds = await page.EvaluateAsync<Dictionary<string, double[]>>("""
            () => {
                const scene = globalThis.BABYLON?.EngineStore?.LastCreatedScene;
                const result = {};
                for (const mesh of scene?.meshes ?? []) {
                    if (!mesh.name.startsWith('place-') || mesh.name.startsWith('place-glass')) continue;
                    mesh.computeWorldMatrix(true);
                    const { minimumWorld: a, maximumWorld: b } = mesh.getHierarchyBoundingVectors
                        ? { minimumWorld: mesh.getHierarchyBoundingVectors(true).min, maximumWorld: mesh.getHierarchyBoundingVectors(true).max }
                        : mesh.getBoundingInfo().boundingBox;
                    const q = mesh.rotationQuaternion;
                    result[mesh.name.slice(6)] = [a.x, a.y, a.z, b.x, b.y, b.z, mesh.rotation.y, q ? 1 : 0,
                        mesh.sourceMesh?.rotationQuaternion ? 1 : 0, mesh.sourceMesh?.rotation?.y ?? NaN];
                }
                return result;
            }
            """)).Count >= Placements.Length, "the Babylon.js game placed the assets", 90_000);
        await page.CloseAsync();
        return bounds!;
    }

    private static async Task<Dictionary<string, double[]>> GraphicsBoundsAsync(IBrowser browser, Uri url)
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync(url.AbsoluteUri);
        Dictionary<string, double[]>? bounds = null;
        await WaitAsync(async () =>
        {
            var stats = await page.EvaluateAsync<JsonElement>("async () => globalThis.ultimaGraphicsStats ? await globalThis.ultimaGraphicsStats() : null");
            if (stats.ValueKind != JsonValueKind.Object) return false;
            bounds = stats.GetProperty("placementBounds").EnumerateObject().Where(p => !p.Name.StartsWith('$'))
                .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(v => v.GetDouble()).ToArray());
            return bounds.Count >= Placements.Length;
        }, "the Graphics scene placed the assets", 90_000);
        await page.CloseAsync();
        return bounds!;
    }
}
