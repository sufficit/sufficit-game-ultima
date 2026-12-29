using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Garden
{
    internal static async Task RunAsync(IBrowser browser)
    {
        // The scenario writes to a disposable loopback API. Use a provider fixture
        // that returns 503 for "provedor fora" and a path, lamp, and flowers for the garden request.
        var api = Environment.GetEnvironmentVariable("ULTIMA_GARDEN_API");
        if (!Uri.TryCreate(api, UriKind.Absolute, out var endpoint) || !endpoint.IsLoopback)
            throw new InvalidOperationException("ULTIMA_GARDEN_API deve apontar para a API de teste em loopback.");
        var url = new UriBuilder(GameUrl(forceWebGl: true))
        {
            Query = $"rede=0&gpu=0&guardian=local&api={Uri.EscapeDataString(endpoint.GetLeftPart(UriPartial.Authority))}" +
                (MainThread ? "&render=main" : "") + RendererQuery
        };
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
        var errors = TrackErrors(page);
        await page.AddInitScriptAsync("""
            document.addEventListener('DOMContentLoaded', () => {
                const status = game.aiCpu.status;
                game.aiCpu.status = () => window.gardenCpuReady
                    ? { state: 'ready', progress: 1, detail: 'Motor de teste' } : status();
                game.aiCpu.garden = (prompt, text, tokens, history, signal, tools) => {
                    window.lastGardenCpuPrompt = text;
                    const plan = (reply, actions) => JSON.stringify({calls:[{type:'function',function:{
                        name:'submit_garden_plan', arguments:JSON.stringify({reply,actions})
                    }}]});
                    if (text === 'Deixe a samambaia duas vezes mais alta e gire um pouco') {
                        const tool = (name, arguments_) => JSON.stringify({calls:[{type:'function',function:{
                            name, arguments:JSON.stringify(arguments_)
                        }}]});
                        const nearby = 'Cenário próximo (somente leitura). Use estes dados se forem suficientes para localizar o que foi pedido: ';
                        const inspected = 'Resultado da inspeção (somente leitura). Responda ao pedido original usando esses dados: ';
                        const initial = tools.some(entry => entry.function.name === 'inspect_scene');
                        const prefix = initial ? nearby : inspected;
                        const lines = prompt.split('\n').filter(item => item.startsWith(nearby) || item.startsWith(inspected));
                        if (lines.length !== 1 || !lines[0].startsWith(prefix)) throw Error('Expected one current scene observation.');
                        const scene = JSON.parse(lines[0].slice(prefix.length));
                        if (initial) {
                            if (!Number.isFinite(scene.player.x) || !scene.instances.some(item => item.asset === 'flora.fern'))
                                throw Error('Expected real player and placement context on the first model call.');
                            return tool('inspect_scene', {asset:'flora.fern',x:3,z:-12,radius:1});
                        }
                        // The inspection arrives as a correlated tool receipt.
                        if (scene.outcome !== 'succeeded') throw Error('Expected a successful scene inspection.');
                        const fern = scene.result.instances.find(p => p.asset === 'flora.fern' && p.x === 3);
                        return plan('Ajustei a samambaia.',
                            [{action: 'customize', uid: fern.uid, parameters: {scaleY: 2, rotationY: 1.2}}]);
                    }
                    if (text === 'Plante outra samambaia mantendo o tamanho padrão')
                        return plan('Plantei a outra samambaia.', [{action: 'place', asset: 'flora.fern', x: 6, z: -12}]);
                    return prompt.includes('prop.lantern') && text === 'Plante uma samambaia'
                        ? plan('Uma samambaia para o jardim.', [{action: 'place', asset: 'flora.fern', x: 3, z: -12}])
                        : 'Resposta de teste sem JSON';
                };
            }, { once: true });
            """);
        await page.GotoAsync(url.Uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitAsync(() => page.EvaluateAsync<bool>("() => !!window.game?.live?.token()"), "sessão do jardim ativa");
        await WaitAsync(() => page.EvaluateAsync<bool>("async () => (await game.build.state())?.chunks >= 25"), "jardim carregado");
        Check(await page.EvaluateAsync<string>("() => game.mode") == Mode, "modo do renderizador", Mode);
        Check(await page.EvaluateAsync<bool>("() => game.teleportToGuardian()"), "chega à Guardiã");
        await WaitAsync(async () => await ReadAsync<Position?>(page, """
            async () => (await (await fetch(game.live.api() + '/v1/game/state',
                { headers: { 'X-Game-Token': game.live.token() } })).json()).me
            """) is { Z: < -10 }, "pose chegou ao servidor");
        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.PressAsync("e");
        await page.Locator(".ultima-dialog").WaitForAsync();

        async Task AskAsync(string message)
        {
            await page.Locator("#dialog-input").FillAsync(message);
            await page.GetByRole(AriaRole.Button, new() { Name = "Enviar para a Guardiã", Exact = true }).ClickAsync();
        }

        const string appliedReceipt = "Apliquei as mudanças no jardim.";
        var initial = await MapAsync(page);
        await AskAsync("provedor fora");
        await page.GetByText("A IA do servidor está indisponível.", new() { Exact = false }).WaitForAsync();
        Check(!(await MapAsync(page)).Placements.Any(p => p.Asset == "prop.lantern" &&
            initial.Placements.All(old => old.Uid != p.Uid)), "IA indisponível não cria luminárias");
        await page.EvaluateAsync("""
            async () => {
                const result = await fetch(game.live.api() + '/v1/game/garden/edits', {
                    method:'POST', headers:{'Content-Type':'application/json','X-Game-Token':game.live.token()},
                    body:JSON.stringify({actions:[
                        {action:'place',asset:'prop.lantern',x:-1.8,z:-11},
                        {action:'place',asset:'prop.lantern',x:1.8,z:-11}
                    ]})
                });
                if (!result.ok) throw Error('Could not seed the garden.');
                game.live.paintMap((await result.json()).map);
            }
            """);
        var lit = await MapAsync(page);
        var lampIds = lit.Placements.Where(p => p.Asset == "prop.lantern").Select(p => p.Uid).ToArray();
        Check(lampIds.Length == 2, "The fixture placed two lanterns in the map.");
        await WaitAsync(() => GraphicsRenderer ? LanternsLitAsync(page, lampIds) : RenderAsync<bool>(page, """
            ids => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const lights = scene.lights.filter(light => light.name.startsWith('garden-light-') && light.isEnabled());
                return ids.every(id => {
                    const mesh = scene.getMeshByName('place-' + id);
                    return mesh?.isVisible && lights.some(light => light.position.x === mesh.position.x &&
                        light.position.z === mesh.position.z && light.intensity > 0);
                });
            }
            """, lampIds), "as duas luminárias visíveis e acesas");
        await ApplyModelToolAsync("prop.lantern", "poleHeight", "add", 1);
        await ApplyModelToolAsync("prop.lantern", "lightLumens", "set", 280);
        await ApplyModelToolAsync("prop.lantern", "lightRgb", "set", "#2355FF");
        await WaitAsync(() => GraphicsRenderer ? LanternsCustomizedAsync(page, lampIds) : RenderAsync<bool>(page, """
            ids => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const lights = scene.lights.filter(light => light.name.startsWith('garden-light-') && light.isEnabled());
                return ids.every(id => {
                    const mesh = scene.getMeshByName('place-' + id);
                    return mesh?.isVisible && lights.some(light => light.position.x === mesh.position.x &&
                        light.position.z === mesh.position.z && Math.abs(light.position.y - mesh.position.y - 2.57) < 0.001 &&
                        light.intensity > 1.05 && light.intensity < 3 &&
                        Math.abs(light.diffuse.r - 35/255) < 0.001 && light.diffuse.b === 1);
                });
            }
            """, lampIds), "Lantern height, luminous power and color reach the scene.");

        async Task ApplyModelToolAsync(string asset, string parameter, string operation, object value)
        {
            var response = await ReadAsync<int>(page, """
                async args => (await fetch(game.live.api() + '/v1/game/garden/tools', {
                    method: 'POST', headers: {'Content-Type':'application/json','X-Game-Token':game.live.token()},
                    body: JSON.stringify({name:'customize_model',arguments:args})
                })).status
                """, new { asset, parameter, operation, value });
            Check(response == 200, "The generic model tool succeeds.", new { asset, parameter, response });
        }

        await page.EvaluateAsync("() => { window.gardenCpuReady = false; }");
        var beforePlan = await MapAsync(page);
        await AskAsync("Luminária, flores e trilha");
        await page.GetByText("Proponho 3 alterações no jardim. Quer aplicar?", new() { Exact = true }).WaitForAsync();
        Check((await MapAsync(page)).Revision == beforePlan.Revision, "The hosted preview does not edit the map.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true }).ClickAsync();
        await page.Locator(".ultima-dialog__line").GetByText(appliedReceipt, new() { Exact = true }).WaitForAsync();
        var edited = await MapAsync(page);
        Check(edited.Revision == beforePlan.Revision + 7, "The confirmation applies five brushes and two objects.");
        var previous = lit.Placements.Select(p => p.Uid).ToHashSet(StringComparer.Ordinal);
        var lantern = edited.Placements.Single(p => p.Asset == "prop.lantern" && !previous.Contains(p.Uid));
        var flowers = edited.Placements.Single(p => p.Asset == "flora.flowers" && !previous.Contains(p.Uid));
        await WaitAsync(() => GraphicsRenderer ? PlanDrawnAsync(page, lantern.Uid, flowers.Uid) : RenderAsync<bool>(page, """
            ([lamp, flowers]) => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                return scene.getMeshByName('place-' + lamp)?.isVisible === true &&
                    scene.getMeshByName('place-' + flowers)?.isEnabled() === true &&
                    scene.lights.some(light => light.name.startsWith('garden-light-') && light.isEnabled());
            }
            """, new[] { lantern.Uid, flowers.Uid }), "luminária ligada e flores aplicadas à cena");
        await ApplyModelToolAsync("flora.flowers", "tintRgb", "set", "#AA00FF");
        var treeId = await ReadAsync<string>(page, """
            async () => {
                const response = await fetch(game.live.api() + '/v1/game/garden/plants', {
                    method:'POST', headers:{'Content-Type':'application/json','X-Game-Token':game.live.token()},
                    body:JSON.stringify({actions:[{action:'place',asset:'flora.pine',x:3,z:-9}]})
                });
                return (await response.json()).operations[0].uid;
            }
            """);
        await ApplyModelToolAsync("flora.pine", "heightM", "set", 9);
        await WaitAsync(() => GraphicsRenderer ? PlantsCustomizedAsync(page, treeId, flowers.Uid) : RenderAsync<bool>(page, """
            ([tree,flowers]) => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const pine = scene.getMeshByName('place-' + tree);
                const flower = scene.getMeshByName('place-' + flowers);
                if (!pine || !flower) return false;
                const bounds = pine.getBoundingInfo().boundingBox;
                const materials = flower.material.subMaterials ?? [flower.material];
                return Math.abs((bounds.maximum.y - bounds.minimum.y) * pine.scaling.y - 9) < 0.01 &&
                    materials.length > 0 && materials.every(material => {
                        const color = material?.albedoColor ?? material?.diffuseColor;
                        return color && Math.abs(color.r - 170/255) < 0.001 && color.g === 0 && color.b === 1;
                    });
            }
            """, new[] { treeId, flowers.Uid }), "Tree geometry and flower material use the API properties.");
        edited = await MapAsync(page);
        await page.EvaluateAsync("() => { window.gardenCpuReady = true; }");
        var serverCalls = 0;
        page.Request += (_, req) =>
        {
            if (req.Url.EndsWith("/v1/game/garden/dialog")) Interlocked.Increment(ref serverCalls);
        };
        await AskAsync("provedor fora");
        await page.GetByText("A IA local não conseguiu propor uma edição válida.", new() { Exact = false }).WaitForAsync();
        Check(serverCalls == 0, "falha local não transmite a fala ao provedor remoto");
        Check((await MapAsync(page)).Revision == edited.Revision, "resposta inválida preserva o jardim");
        await AskAsync("Plante uma samambaia");
        await page.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true }).ClickAsync();
        await page.Locator(".ultima-dialog__line").GetByText(appliedReceipt, new() { Exact = true }).WaitForAsync();
        var fern = (await MapAsync(page)).Placements.Single(p => p.Asset == "flora.fern");
        await AskAsync("Plante outra samambaia mantendo o tamanho padrão");
        await page.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true }).ClickAsync();
        await page.Locator(".ultima-dialog__line").GetByText(appliedReceipt, new() { Exact = true }).WaitForAsync();
        var original = (await MapAsync(page)).Placements.Single(p => p.Asset == "flora.fern" && p.Uid != fern.Uid);
        var beforeInspection = await MapAsync(page);
        await AskAsync("Deixe a samambaia duas vezes mais alta e gire um pouco");
        var applyInspected = page.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true });
        await applyInspected.WaitForAsync();
        Check((await MapAsync(page)).Revision == beforeInspection.Revision, "Inspection and proposal leave the world unchanged.");
        await applyInspected.ClickAsync();
        await page.Locator(".ultima-dialog__line").GetByText(appliedReceipt, new() { Exact = true }).WaitForAsync();
        var changed = (await MapAsync(page)).Placements.Single(p => p.Uid == fern.Uid);
        Check(changed.Parameters is { ScaleY: 2, RotationY: 1.2 }, "o plano alterou os parâmetros da mesma samambaia");
        await WaitAsync(() => GraphicsRenderer ? FernsCoexistAsync(page, fern.Uid, original.Uid) : RenderAsync<bool>(page, """
            ([uid, defaultUid]) => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const mesh = scene.getMeshByName('place-' + uid);
                const other = scene.getMeshByName('place-' + defaultUid);
                return mesh?.isVisible && mesh.scaling.x === 1 && mesh.scaling.y === 2 &&
                    mesh.scaling.z === 1 && mesh.rotation.y === 1.2 &&
                    other?.isVisible && other.scaling.y === 1 && other.rotation.y === 0;
            }
            """, new[] { fern.Uid, original.Uid }), "a samambaia alterada e a variante padrão coexistem");
        Check(errors.IsEmpty, "erros no navegador", errors);
        Log(new { mode = Mode, edited.Revision, lantern = lantern.Uid, flowers = flowers.Uid });
    }

    private static Task<Map> MapAsync(IPage page) =>
        ReadAsync<Map>(page, "async () => (await fetch(game.live.api() + '/v1/game/map')).json()");
}
