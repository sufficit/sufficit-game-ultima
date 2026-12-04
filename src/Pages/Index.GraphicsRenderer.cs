using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Browser;

namespace Ultima.Pages;

public partial class Index
{
    // ?renderer=graphics draws the game with Sufficit.Graphics instead of Babylon.js (docs/PLAN-GRAPHICS-RENDERER.md,
    // checkpoint 9): the same page, interface and live session over the scene of js/graphics-game.js. What the scene
    // does not draw yet is simply absent; calls to window.game it does not understand are ignored.
    private IJSObjectReference? _graphicsModule;
    private DotNetObjectReference<GraphicsHost>? _graphicsHost;

    // The address chooses with ?renderer=graphics or ?renderer=babylon; otherwise the deployment's default applies
    // (the ultima-renderer meta tag of index.html).
    private async Task<bool> UseGraphicsRendererAsync()
    {
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query).Get("renderer");
        _graphicsModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
        return (query ?? await _graphicsModule.InvokeAsync<string>("defaultRenderer")) == "graphics";
    }

    // Starts the renderer chosen: Babylon.js through window.game, or the Graphics scene.
    private async Task<bool> StartEngineAsync(Ultima.Environments.EnvironmentDefinition environment, Ultima.Models.Core.HumanoidProfile? profile) =>
        await UseGraphicsRendererAsync()
            ? await StartGraphicsRendererAsync(environment.Id, profile)
            : await JS.InvokeAsync<bool>("game.init", "game-canvas", _bridge, _modelsRef, environment.Id, environment.Terrain, null, profile, _liveGraphics.ToInterop());

    private async Task<bool> StartGraphicsRendererAsync(string environment, Ultima.Models.Core.HumanoidProfile? profile)
    {
        var module = _graphicsModule!;
        Live.View = new GraphicsWorldView((kind, json) => module.InvokeVoidAsync("world", kind, json));
        Models.Register = async (json, placeholder) =>
        {
            if (!placeholder) await module.InvokeVoidAsync("world", "models", json);
        };
        _graphicsHost = DotNetObjectReference.Create(new GraphicsHost(_bridge!.Value));
        try
        {
            await module.InvokeVoidAsync("startHost", "game-canvas", _graphicsHost, _bridge, environment,
                _liveGraphics.ViewportScale, _liveGraphics.GraphicsRendererLevels());
        }
        catch (JSException error)
        {
            // A transferred canvas cannot be reused by WebGL. Reload once with an explicit renderer.
            Console.WriteLine($"[Graphics] {error.Message}. Usando Babylon com WebGL.");
            Navigation.NavigateTo(Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
                { ["renderer"] = "babylon", ["gpu"] = "0" }), forceLoad: true, replace: true);
            return false;
        }
        // The player's identity chooses the dressed avatar's outfit, as in the Babylon.js game.
        if (await JS.InvokeAsync<string?>("game.player.uuid") is { Length: > 0 } identity)
            await module.InvokeVoidAsync("world", "identity", identity);
        // ?outfit=hoodie or long-sleeve dresses the avatar from the long-sleeve file, as in the Babylon.js game.
        if (System.Web.HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query).Get("outfit") is { Length: > 0 } outfit)
            await module.InvokeVoidAsync("world", "outfit", outfit);
        // The player's body profile shapes the rig; the villager model the loader builds uses the same profile.
        if (profile is not null)
            await module.InvokeVoidAsync("world", "profile", System.Text.Json.JsonSerializer.Serialize(profile, Ultima.Terrain.PlayerBodyJson.Default.HumanoidProfile));
        return true;
    }
}
