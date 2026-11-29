using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DeclarativeWindows
{
    private static async Task VerifyGuardianLightColorAsync(IPage page, ILocator conversation, ILocator draft)
    {
        const string tools = "**/v1/game/garden/tools";
        string? mutation = null;
        await page.RouteAsync(tools, route =>
        {
            if (route.Request.Method == "POST")
            {
                mutation = route.Request.PostData;
                return route.FulfillAsync(new() { Json = new { applied = 2, reply = "Atualizei a cor da luz." } });
            }
            return route.FulfillAsync(new() { ContentType = "application/json", Body = """
                {"models":{"prop.lantern":{"label":"Luminária","parameters":{
                    "poleHeight":{"label":"Altura da haste","unit":"m"},
                    "lightRgb":{"label":"Cor da luz","unit":"sRGB24"}}}}}
                """ });
        });
        try
        {
            var line = conversation.Locator(".ultima-dialog__line");
            foreach (var malformedArguments in new[] { "[]", "{\"property\":" })
            {
                await page.EvaluateAsync("""
                    argumentsText => {
                        window.testGardenEdits = true;
                        const invalid = JSON.stringify({calls: [{type: 'function', function: {
                            name: 'set_model_color', arguments: argumentsText
                        }}]});
                        window.guardianReplyQueue = [invalid, invalid];
                    }
                    """, malformedArguments);
                await draft.FillAsync("Deixe as luzes azuis.");
                await Button(conversation, "Enviar para a Guardiã").ClickAsync();
                await line.GetByText("A IA local não conseguiu propor uma edição válida.", new() { Exact = false }).WaitForAsync();
                Check(await page.EvaluateAsync<bool>("() => guardianReplyQueue.length === 0") && mutation is null,
                    "Malformed or non-object arguments get one regeneration and never write.");
            }

            await page.EvaluateAsync("""
                () => {
                    window.testGardenEdits = true;
                    window.guardianReplyQueue = [
                        JSON.stringify({ calls: [{type:'function', function:{name:'submit_garden_plan',
                            arguments:'{"actions":[{"action":"customize"}]}'}}] }),
                        JSON.stringify({ content: 'Posso propor a cor.', calls: [{id:'color-1', type:'function', function:{name:'set_model_color',
                            arguments:'{"property":"prop.lantern/lightRgb","value":"#90EE90"}'}}] })
                    ];
                }
                """);
            await draft.FillAsync("troque a cor das luzes para verde claro");
            await Button(conversation, "Enviar para a Guardiã").ClickAsync();
            await line.GetByText("Definir #90EE90 em Cor da luz", new() { Exact = false }).WaitForAsync();
            Check(mutation is null, "A regenerated color proposal is previewed before writing.");
            Check(await page.EvaluateAsync<bool>("""
                () => guardianReplyQueue.length === 0 &&
                    guardianProbe.prompt.includes('A chamada anterior de personalização estava incompleta') &&
                    guardianProbe.tools.some(entry => entry.function.name === 'set_model_color') &&
                    !guardianProbe.tools.some(entry => entry.function.name === 'submit_garden_plan')
                """), "An incomplete single-property plan gets one targeted regeneration.");
            await Button(conversation, "Aplicar alteração").ClickAsync();
            await line.GetByText("Atualizei a cor da luz.", new() { Exact = false }).WaitForAsync();
            using var call = JsonDocument.Parse(mutation!);
            var args = call.RootElement.GetProperty("arguments");
            Check(call.RootElement.GetProperty("name").GetString() == "customize_model" &&
                args.GetProperty("asset").GetString() == "prop.lantern" &&
                args.GetProperty("parameter").GetString() == "lightRgb" &&
                args.GetProperty("operation").GetString() == "set" &&
                args.GetProperty("value").GetString() == "#90EE90",
                "Confirmation updates only the catalogued light color through the existing editor.");
        }
        finally
        {
            await page.EvaluateAsync("() => { window.testGardenEdits = false; delete window.guardianReplyQueue; }");
            await page.UnrouteAsync(tools);
        }
    }
}
