using Microsoft.Playwright;
using static BrowserTest;

internal static class PlayerOutfitPreview
{
    internal static async Task RunAsync(IBrowser browser)
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        foreach (var outfit in new[] { "long-sleeve", "hoodie", "unknown" })
        {
            await page.GotoAsync(GameUrl(forceWebGl: true) + "&outfit=" + outfit);
            await CheckBuildAsync(page);
            var expected = outfit == "unknown" ? "shirt" : outfit;
            await WaitAsync(async () => await ReadAsync<string>(page, """
                async () => {
                    const status = await window.game?.models?.status();
                    return status?.skinPreview === 'ready' ? status.outfitVariant : '';
                }
                """) == expected, $"The {expected} outfit did not load.");

            var meshes = await RenderAsync<bool[]>(page, """
                () => {
                    const scene = BABYLON.EngineStore.LastCreatedScene;
                    const byMaterial = name => scene.meshes.find(mesh => mesh.material?.name === name);
                    const body = byMaterial('avatar-skin');
                    const shirt = byMaterial('outfit-shirt');
                    const hood = byMaterial('outfit-hood');
                    // 96,000 indices of the body without the 10,081 triangles the trousers and boots cover.
                    return [body?.getTotalIndices() === 65757, shirt?.skeleton === body?.skeleton,
                        !!hood, !!hood?.isEnabled(), !!hood && hood.skeleton === body?.skeleton,
                        !!scene.getMeshByName('outfit-scarf-collar')];
                }
                """);
            Check(meshes[0] && meshes[1] &&
                meshes[2] == (expected != "shirt") && meshes[3] == (expected == "hoodie") &&
                meshes[4] == (expected != "shirt") && (expected != "hoodie" || !meshes[5]),
                "Outfit layers and hood visibility do not match the preview selection.", new { expected, meshes });
            var fabric = await RenderAsync<bool[]>(page, FabricMaterial);
            Check(fabric.Length == (expected == "shirt" ? 2 : 3) && fabric.All(valid => valid),
                "The cloth layers must render opaque, varying tints over the selected outfit color.", new { expected, fabric });
            Log(new { mode = Mode, expected, meshes });
            if (expected == "hoodie")
            {
                var still = await RenderAsync<double[]>(page, HoodMotion);
                await page.EvaluateAsync("() => game.weather.set('heavy-rain')");
                await WaitAsync(async () => (await RenderAsync<double[]>(page, HoodMotion))
                    .Zip(still, (active, rest) => active - rest).All(value => value > .06),
                    "The sleeves and hood should respond to airflow.");
            }
        }
        Check(errors.IsEmpty, "Browser errors during outfit previews.", errors);
    }

    private const string FabricMaterial = """
        () => BABYLON.EngineStore.LastCreatedScene.meshes
            .filter(mesh => ['outfit-shirt', 'outfit-trousers', 'outfit-hood'].includes(mesh.material?.name))
            .map(mesh => {
                const tint = mesh.getVerticesData(BABYLON.VertexBuffer.ColorKind);
                if (!mesh.useVertexColors || !tint || tint.length !== mesh.getTotalVertices() * 4
                    || mesh.material.needAlphaBlending() || mesh.material.needAlphaTesting()) return false;
                let darkest = 1, lightest = 0;
                for (let i = 0; i < tint.length; i += 4) {
                    if (tint[i] !== tint[i + 1] || tint[i] !== tint[i + 2] || tint[i + 3] !== 1) return false;
                    darkest = Math.min(darkest, tint[i]);
                    lightest = Math.max(lightest, tint[i]);
                }
                return lightest - darkest > .025 && mesh.material.roughness >= .9;
            })
        """;

    private const string HoodMotion = """
        () => BABYLON.EngineStore.LastCreatedScene.meshes
            .filter(mesh => ['outfit-shirt', 'outfit-hood'].includes(mesh.material?.name))
            .map(mesh => [0, 2, 3, 4].reduce((sum, index) =>
                sum + mesh.morphTargetManager.getTarget(index).influence, 0))
        """;
}
