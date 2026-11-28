using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DeclarativeWindows
{
    private static async Task VerifyGuardianQuantityAsync(IPage page, ILocator conversation, ILocator draft)
    {
        const string request = "aumente a altura dessas luminarias";
        string? mutation = null;
        const string tools = "**/v1/game/garden/tools";
        const string context = "**/v1/game/garden/context";
        await page.RouteAsync(tools, route =>
        {
            if (route.Request.Method == "POST")
            {
                mutation = route.Request.PostData;
                return route.FulfillAsync(new() { Json = new { applied = 2, reply = "Atualizei a altura." } });
            }
            return route.FulfillAsync(new() { ContentType = "application/json", Body = """
                {"models":{"prop.lantern":{"label":"Luminária","parameters":{"poleHeight":{"label":"Altura da haste","unit":"m"}}}}}
                """ });
        });
        await page.RouteAsync(context, route => route.FulfillAsync(new() { Json = new { prompt = "Propose a garden edit." } }));
        try
        {
            await page.EvaluateAsync("""
                () => {
                    window.testGardenEdits = true;
                    window.beforeQuantity = window.guardianProbe;
                    window.guardianReplyOverride = JSON.stringify({
                        calls: [{type:'function', function:{name:'customize_model',
                            arguments:'{"property":"prop.lantern/poleHeight","operation":"add"}'}}]
                    });
                }
                """);
            await draft.FillAsync(request);
            await Button(conversation, "Enviar para a Guardiã").ClickAsync();
            await conversation.GetByText("Em quanto você quer aumentar a altura da haste?", new() { Exact = false })
                .WaitForAsync(new() { Timeout = 6000 });
            Check(await draft.InputValueAsync() == request, "The missing amount leaves the proposal request editable.");
            Check(!await Button(conversation, "Aplicar alteração").IsVisibleAsync() && mutation is null,
                "The clarification leaves the map untouched.");
            Check(await page.EvaluateAsync<bool>("() => window.guardianProbe === window.beforeQuantity"),
                "An explicit relative edit without an amount needs no model call.");

            await page.EvaluateAsync("""
                () => {
                    window.guardianReplyOverride = JSON.stringify({
                        calls: [], content: 'A altura das haste aumentou 1 metro.'
                    });
                }
                """);
            var send = Button(conversation, "Enviar para a Guardiã");
            await draft.FillAsync("1 lm");
            await send.ClickAsync();
            await WaitAsync(async () => await send.IsEnabledAsync() &&
                await conversation.GetByText("1 lm", new() { Exact = true }).IsVisibleAsync(),
                "An incompatible unit leaves the measurement request open.");
            Check(!await Button(conversation, "Aplicar alteração").IsVisibleAsync() && mutation is null,
                "An incompatible unit cannot produce a proposal.");

            await draft.FillAsync("1 metro");
            await send.ClickAsync();
            var line = conversation.Locator(".ultima-dialog__line");
            await WaitAsync(async () =>
            {
                var reply = await line.InnerTextAsync();
                return reply.StartsWith("Somar", StringComparison.Ordinal) ||
                    reply.Contains("Nenhuma alteração foi aplicada", StringComparison.Ordinal);
            }, "The quantified request has an outcome.", 6000);
            Check((await line.InnerTextAsync()).Contains("Altura da haste", StringComparison.Ordinal),
                "The quantified request produces a preview of the catalogued property.", await line.InnerTextAsync());
            Check(mutation is null, "The quantified proposal still waits for confirmation.");
            Check(await page.EvaluateAsync<bool>("() => window.guardianProbe === window.beforeQuantity"),
                "The quantity-only reply is resolved without trusting the model's text.");
            Check(!await conversation.GetByText("A altura das haste aumentou 1 metro.").IsVisibleAsync(),
                "The unconfirmed claim is never shown.");
            await Button(conversation, "Aplicar alteração").ClickAsync();
            await conversation.GetByText("Apliquei as mudanças no jardim.", new() { Exact = false }).WaitForAsync();
            Check(mutation is not null, "Confirmation reaches the existing editor.");
            using var call = JsonDocument.Parse(mutation!);
            var args = call.RootElement.GetProperty("arguments");
            Check(args.GetProperty("asset").GetString() == "prop.lantern" &&
                args.GetProperty("parameter").GetString() == "poleHeight" &&
                args.GetProperty("value").GetDouble() == 1, "Only the requested property and amount are submitted.");
        }
        finally
        {
            await page.EvaluateAsync("() => { window.testGardenEdits = false; delete window.guardianReplyOverride; }");
            await page.UnrouteAsync(tools);
            await page.UnrouteAsync(context);
        }
    }
}
