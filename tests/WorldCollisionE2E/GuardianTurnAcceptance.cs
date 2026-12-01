using System.Text;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static class GuardianTurnAcceptance
{
    private const string Tools = "/v1/game/garden/tools";
    private const string Map = "/v1/game/map";

    internal static async Task RunAsync(IBrowser browser)
    {
        var api = LocalEndpoint("ULTIMA_GARDEN_API");
        LocalEndpoint("ULTIMA_SITE");
        using var client = new HttpClient { BaseAddress = api, Timeout = TimeSpan.FromSeconds(15) };
        using var fixture = JsonDocument.Parse(await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "turn-acceptance.v1.json")));
        var reject = fixture.RootElement.GetProperty("rejectToolWithoutMutation");
        var replay = fixture.RootElement.GetProperty("replayAfterLostReceipt");
        var truncated = fixture.RootElement.GetProperty("truncatedModelReply");
        var initial = replay.GetProperty("initial").GetInt32();
        var confirmed = replay.GetProperty("confirmed").GetInt32();

        using var session = await CommandAsync("/v1/game/sessions", new { name = "Turn acceptance fixture" });
        client.DefaultRequestHeaders.Add("X-Game-Token", session.RootElement.GetProperty("token").GetString());
        try
        {
            using var pose = await CommandAsync("/v1/game/command", new { action = "pose", x = 0, z = -12 });
            using var planted = await CommandAsync("/v1/game/garden/decor", new
            {
                actions = new[] { new { action = "place", asset = "prop.lantern", x = 2, z = -12,
                    parameters = new { lightLumens = initial } } },
            });
            var uid = planted.RootElement.GetProperty("operations")[0].GetProperty("uid").GetString()!;
            Check((await ReadStateAsync(uid)).Value == initial, "The isolated garden starts at the specified value.");

            await using var context = await browser.NewContextAsync();
            var page = await context.NewPageAsync();
            var errors = TrackErrors(page);
            await page.RouteAsync("**/js/guardian-genius.mjs", async route =>
            {
                var response = await route.FetchAsync();
                var module = (await response.TextAsync()).Replace("export async function save(", "async function saveOriginal(",
                    StringComparison.Ordinal);
                await route.FulfillAsync(new() { Response = response, Body = module + ConcurrentSaveFixture });
            });
            await page.AddInitScriptAsync(InitScript(api, client.DefaultRequestHeaders.GetValues("X-Game-Token").Single(), uid));
            await page.GotoAsync(GameUrl(forceWebGl: true) + "&guardian=local",
                new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            await WaitAsync(() => page.EvaluateAsync<bool>("() => game.teleportToGuardian()"), "The Guardian is reachable.");
            await page.Locator("#game-canvas").FocusAsync();
            await page.Locator(".ultima-hint").GetByText("para conversar").WaitForAsync();
            await page.Keyboard.PressAsync("e");
            var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Conversa com a Guardiã" });
            var confirm = dialog.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true });
            var draft = dialog.Locator("#dialog-input");
            var send = dialog.GetByRole(AriaRole.Button, new() { Name = "Enviar para a Guardiã", Exact = true });
            var line = dialog.Locator(".ultima-dialog__line");
            var reply = reject.GetProperty("reply").GetString()!;

            // Opening the conversation first restores any pending proposal (network and module load); on a
            // loaded runner in main mode that can take longer than the default five seconds.
            await Assertions.Expect(send).ToBeEnabledAsync(new() { Timeout = 30_000 });
            var beforeTruncated = await ReadStateAsync(uid);
            await page.EvaluateAsync("""
                ({ amount, partial }) => { window.guardianAmount = amount; window.guardianPartial = partial; }
                """, new { amount = replay.GetProperty("amount").GetInt32(), partial = truncated.GetProperty("partialText").GetString() });
            await draft.FillAsync(truncated.GetProperty("input").GetString()!);
            await send.ClickAsync();
            await line.GetByText("A IA local interrompeu a resposta antes de concluir. Nenhuma alteração foi aplicada.").WaitForAsync();
            Check(!await confirm.IsVisibleAsync() && await ReadStateAsync(uid) == beforeTruncated,
                "A truncated answer cannot offer confirmation or change the world.");
            Check(await page.EvaluateAsync<bool>("""
                async () => {
                    const module = await import('./js/guardian-genius.mjs');
                    return await module.load(module.guardianConversationId()) === null;
                }
                """), "A truncated answer is not recorded in Guardian history.");
            await page.EvaluateAsync("() => delete window.guardianPartial");

            await page.EvaluateAsync("() => { window.guardianSaveFault = 'absent'; window.guardianFaultGenerations = 0; window.guardianFaultSaveAttempts = 0; }");
            await draft.FillAsync(reject.GetProperty("input").GetString()!);
            await page.EvaluateAsync("value => window.guardianAmount = value", reject.GetProperty("amount").GetInt32());
            await send.ClickAsync();
            await line.GetByText("Não consegui confirmar se a resposta foi salva.", new() { Exact = false })
                .WaitForAsync(new() { Timeout = 12000 });
            Check(await page.EvaluateAsync<bool>("""
                async () => {
                    const module = await import('./js/guardian-genius.mjs');
                    return window.guardianFaultGenerations === 1 && window.guardianFaultSaveAttempts === 1
                        && await module.load(module.guardianConversationId()) === null;
                }
                """), "An unconfirmed write without a record leaves history empty and runs inference only once.");
            Check(await draft.InputValueAsync() == reject.GetProperty("input").GetString()
                && !await confirm.IsVisibleAsync() && await ReadStateAsync(uid) == beforeTruncated,
                "An unknown commit keeps the draft, offers no confirmation and leaves the world unchanged.");

            await page.EvaluateAsync("() => { window.guardianSaveFault = 'committed'; window.guardianFaultGenerations = 0; window.guardianFaultSaveAttempts = 0; }");
            await AskAsync(reject);
            Check(await page.EvaluateAsync<bool>("""
                async () => {
                    const module = await import('./js/guardian-genius.mjs');
                    const saved = JSON.parse(await module.load(module.guardianConversationId()));
                    return window.guardianFaultGenerations === 1 && window.guardianFaultSaveAttempts === 1
                        && saved.revision === 1 && saved.turns.length === 1 && !!saved.turns[0].assistant;
                }
                """), "A committed reply and its proposal are recovered without another inference or save.");
            var original = await ReadStateAsync(uid);
            await confirm.ClickAsync();
            await line.GetByText(reply, new() { Exact = true }).WaitForAsync();
            var afterRejection = await ReadStateAsync(uid);
            Check(afterRejection == original, "Rejection preserves the world revision and lamp value.",
                new { before = original.Value, after = afterRejection.Value, original.Revision, afterRevision = afterRejection.Revision });

            string? request = null;
            string? firstReceipt = null;
            var mutations = 0;
            await page.RouteAsync("**/v1/game/garden/tools", async route =>
            {
                var body = route.Request.PostData;
                if (route.Request.Method != "POST" || body is null)
                {
                    await route.ContinueAsync();
                    return;
                }
                using var command = JsonDocument.Parse(body);
                if (!command.RootElement.TryGetProperty("operationId", out _))
                {
                    await route.ContinueAsync();
                    return;
                }
                mutations++;
                request = body;
                var response = await route.FetchAsync();
                Check(response.Ok, "The server accepted the edit before the response was lost.", response.Status);
                firstReceipt = await response.TextAsync();
                await route.AbortAsync();
            });

            await page.EvaluateAsync("() => window.guardianConcurrent = true");
            await AskAsync(replay, amount: 33);
            await line.GetByText("Prévia vencedora: aumentar em 50 lm.", new() { Exact = true }).WaitForAsync();
            await ReopenAsync();
            await line.GetByText("Prévia vencedora: aumentar em 50 lm.", new() { Exact = true }).WaitForAsync();
            await confirm.ClickAsync();
            await line.GetByText("Não consegui confirmar o ajuste.", new() { Exact = false }).WaitForAsync();
            var changed = await ReadStateAsync(uid);
            Check(changed.Value == confirmed && changed.Revision == original.Revision + 1,
                "The isolated server applied exactly the specified edit.");
            Check(request is not null && firstReceipt is not null, "The lost response has a captured receipt.");
            using var originalReceipt = JsonDocument.Parse(firstReceipt!);
            Check(originalReceipt.RootElement.GetProperty("applied").GetInt32() == 1,
                "The lost receipt confirms only one placement operation.");
            using var replayRequest = JsonDocument.Parse(request!);
            var operationId = replayRequest.RootElement.GetProperty("operationId").GetString();
            using var receipt = JsonDocument.Parse(await client.GetByteArrayAsync("/v1/game/garden/receipt?operationId=" + operationId));
            Check(JsonElement.DeepEquals(originalReceipt.RootElement.GetProperty("operations"), receipt.RootElement.GetProperty("operations")),
                "The read-only receipt matches the original operations.");
            using var unauthenticated = new HttpClient { BaseAddress = api, Timeout = TimeSpan.FromSeconds(15) };
            using var denied = await unauthenticated.GetAsync("/v1/game/garden/receipt?operationId=" + operationId);
            Check((int)denied.StatusCode == 401, "A garden receipt requires the owning game session.");
            await ReopenAsync();
            await line.GetByText("Apliquei as mudanças no jardim.", new() { Exact = false }).WaitForAsync();
            var recovered = await ReadStateAsync(uid);
            Check(mutations == 1 && recovered == changed,
                "Reopening recovers the receipt without reposting the edit.", new { mutations, changed, recovered });
            using var replayed = await CommandAsync(Tools, replayRequest.RootElement);
            Check(replayed.RootElement.GetProperty("revision").GetInt64() ==
                originalReceipt.RootElement.GetProperty("revision").GetInt64() &&
                JsonElement.DeepEquals(replayed.RootElement.GetProperty("operations"),
                    originalReceipt.RootElement.GetProperty("operations")) && await ReadStateAsync(uid) == changed,
                "Replaying the exact browser request returns the same receipt without a second edit.");
            Check(!await confirm.IsVisibleAsync() && errors.IsEmpty, "The browser consumed the confirmation without a page error.");
            Log(new { scenario = "guardian-turn-acceptance", initial = original.Value, final = changed.Value,
                originalRevision = original.Revision, finalRevision = changed.Revision, replayed = true });

            async Task ReopenAsync()
            {
                await page.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded });
                await WaitAsync(() => page.EvaluateAsync<bool>("() => game.teleportToGuardian()"), "The Guardian is reachable after reload.");
                await page.Locator("#game-canvas").FocusAsync();
                await page.Locator(".ultima-hint").GetByText("para conversar").WaitForAsync();
                await page.Keyboard.PressAsync("e");
            }

            async Task AskAsync(JsonElement scenario, int? amount = null)
            {
                await page.EvaluateAsync("value => window.guardianAmount = value", amount ?? scenario.GetProperty("amount").GetInt32());
                await draft.FillAsync(scenario.GetProperty("input").GetString()!);
                await send.ClickAsync();
                await confirm.WaitForAsync();
            }
        }
        finally
        {
            using var leave = await CommandAsync("/v1/game/leave", new { });
        }

        async Task<JsonDocument> CommandAsync(string path, object body)
        {
            using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var response = await client.PostAsync(path, content);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException($"{path} returned HTTP {(int)response.StatusCode}.");
            return JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync());
        }

        async Task<(long Revision, int Value)> ReadStateAsync(string uid)
        {
            using var map = JsonDocument.Parse(await client.GetByteArrayAsync(Map));
            var root = map.RootElement;
            var item = root.GetProperty("placements").EnumerateArray()
                .Single(placement => placement.GetProperty("uid").GetString() == uid);
            return (root.GetProperty("revision").GetInt64(), item.GetProperty("parameters").GetProperty("lightLumens").GetInt32());
        }
    }

    private const string ConcurrentSaveFixture = """

        export async function save(id, revision, json, metadata) {
            if (window.guardianSaveFault || window.guardianFaultSaveAttempts !== undefined) {
                window.guardianFaultSaveAttempts = (window.guardianFaultSaveAttempts ?? 0) + 1;
                const fault = window.guardianSaveFault;
                window.guardianSaveFault = null;
                if (fault) {
                    if (fault === 'committed' && !await saveOriginal(id, revision, json, metadata))
                        throw new Error('The fixture expected an IndexedDB commit before withholding the acknowledgment.');
                    return new Promise(() => {});
                }
            }
            if (metadata !== null && window.guardianConcurrent) {
                window.guardianConcurrent = false;
                const proposal = JSON.parse(metadata);
                proposal.arguments.value = 50;
                proposal.preview = 'Prévia vencedora: aumentar em 50 lm.';
                const snapshot = JSON.parse(json);
                snapshot.turns.at(-1).assistant = proposal.preview;
                if (!await saveOriginal(id, revision, JSON.stringify(snapshot), JSON.stringify(proposal)))
                    throw new Error('The fixture could not commit the competing result.');
            }
            return await saveOriginal(id, revision, json, metadata);
        }
        """;

    private static Uri LocalEndpoint(string key) =>
        Uri.TryCreate(Environment.GetEnvironmentVariable(key), UriKind.Absolute, out var uri) && uri.IsLoopback &&
        uri.Scheme == Uri.UriSchemeHttp ? uri : throw new InvalidOperationException($"{key} must be a loopback HTTP URL.");

    private static string InitScript(Uri api, string token, string uid) => $$"""
        document.addEventListener('DOMContentLoaded', () => {
            game.live.api = () => {{JsonSerializer.Serialize(api.AbsoluteUri.TrimEnd('/'))}};
            game.live.token = () => {{JsonSerializer.Serialize(token)}};
            game.aiCpu.status = () => ({ state: 'ready', modelKey: 'lfm350' });
            game.aiCpu.garden = () => {
                if (window.guardianFaultGenerations !== undefined) window.guardianFaultGenerations++;

                const text = JSON.stringify({ content: window.guardianPartial, calls: [{
                    id: 'garden-fixture-call', type: 'function', function: {
                        name: 'customize_model',
                        arguments: JSON.stringify({ property: 'prop.lantern/lightLumens', operation: 'add',
                            value: window.guardianAmount, uid: {{JsonSerializer.Serialize(uid)}} })
                    }
                }] });
                return window.guardianPartial ? { text, finishReason: 'length' } : text;
            };
        }, { once: true });
        """;
}
