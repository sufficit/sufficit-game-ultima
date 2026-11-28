using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DeclarativeWindows
{
    private static async Task VerifyGuardianQuantityAsync(IPage page, ILocator conversation, ILocator draft)
    {
        const string request = "aumente a altura dessas luminarias";
        const string question = "Em quanto devo aumentar a altura?";
        const string claim = "A altura das haste aumentou 1 metro.";
        const string tools = "**/v1/game/garden/tools";
        string? mutation = null;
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
        try
        {
            await page.EvaluateAsync("""
                question => {
                    window.testGardenEdits = true;
                    window.guardianReplyOverride = JSON.stringify({
                        calls: [{type:'function', function:{name:'ask_clarification',
                            arguments:JSON.stringify({question})}}]
                    });
                }
                """, question);
            var send = Button(conversation, "Enviar para a Guardiã");
            var confirm = Button(conversation, "Aplicar alteração");
            await draft.FillAsync(request);
            await send.ClickAsync();
            var line = conversation.Locator(".ultima-dialog__line");
            await line.GetByText(question, new() { Exact = true }).WaitForAsync();
            Check(await draft.InputValueAsync() == request && mutation is null && !await confirm.IsVisibleAsync(),
                "A model clarification leaves the request editable and the garden unchanged.");
            Check(await page.EvaluateAsync<bool>("""
                () => guardianProbe.prompt.includes('Guardian profile fixture marker.')
                    && guardianProbe.prompt.includes('prop.lantern/poleHeight')
                """), "The browser supplied the external instruction profile and current model catalog.");

            await page.EvaluateAsync("""
                claim => { window.guardianReplyOverride = JSON.stringify({ calls: [], content: claim }); }
                """, claim);
            await draft.FillAsync("1 metro");
            await send.ClickAsync();
            await line.GetByText("Ainda não tenho uma proposta válida.", new() { Exact = false }).WaitForAsync();
            Check(mutation is null && !await confirm.IsVisibleAsync() && !await conversation.GetByText(claim).IsVisibleAsync(),
                "Unstructured model text cannot serve as an edit receipt.");

            await page.EvaluateAsync("""
                () => {
                    window.guardianReplyOverride = JSON.stringify({
                        calls: [{type:'function', function:{name:'submit_garden_plan',
                            arguments:'{"reply":"Alterei as luzes","actions":[{"operation":"add"}]}'}}]
                    });
                }
                """);
            await send.ClickAsync();
            await line.GetByText("A IA local não conseguiu propor uma edição válida.", new() { Exact = false }).WaitForAsync();
            Check(mutation is null && !await confirm.IsVisibleAsync(),
                "A malformed plan is rejected before it reaches the preview.");

            await page.EvaluateAsync("""
                () => {
                    window.guardianReplyOverride = JSON.stringify({
                        calls: [{type:'function', function:{name:'customize_model',
                            arguments:'{"property":"prop.lantern/poleHeight","operation":"add","value":1}'}}]
                    });
                }
                """);
            await draft.FillAsync("1 metro");
            await send.ClickAsync();
            await line.GetByText("Somar 1 m em Altura da haste", new() { Exact = false }).WaitForAsync();
            Check(await page.EvaluateAsync<bool>("""
                expected => guardianProbe.text === '1 metro' &&
                    guardianProbe.history.some(turn => turn.user === expected.request && turn.assistant === expected.question)
                """, new { request, question }), "The model receives the original request and its own question.");
            Check(mutation is null, "The model proposal waits for explicit approval.");
            await confirm.ClickAsync();
            await line.GetByText("Apliquei as mudanças no jardim.", new() { Exact = false }).WaitForAsync();
            Check(mutation is not null, "Confirmation reaches the existing editor.");
            using var call = JsonDocument.Parse(mutation!);
            var args = call.RootElement.GetProperty("arguments");
            Check(args.GetProperty("asset").GetString() == "prop.lantern" &&
                args.GetProperty("parameter").GetString() == "poleHeight" &&
                args.GetProperty("value").GetDouble() == 1, "Confirmation submits the model's exact validated tool proposal.");
        }
        finally
        {
            await page.EvaluateAsync("() => { window.testGardenEdits = false; delete window.guardianReplyOverride; }");
            await page.UnrouteAsync(tools);
        }
    }
}
