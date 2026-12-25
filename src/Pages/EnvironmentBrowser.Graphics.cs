using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Browser;
using Ultima.Environments;
using Ultima.Models.Core;

namespace Ultima.Pages;

public partial class EnvironmentBrowser
{
    private IJSObjectReference? _rendererModule;
    private IJSObjectReference? _interiorGraphics;
    private DotNetObjectReference<GraphicsHost>? _interiorHost;

    private async Task<bool> StartEnvironmentAsync(SceneSettings definition, HumanoidProfile? profile)
    {
        // The address chooses as on the game page (RendererChoice): ?renderer=..., then the render=main and gpu=0
        // switches of Babylon.js, then the deployment's default (the ultima-renderer meta tag of index.html). Only
        // the Graphics scene fills _interiorGraphics: RegisterEnvironmentModelAsync tells the two renderers apart by
        // that field.
        _rendererModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
        if (!RendererChoice.IsGraphics(new Uri(Navigation.Uri),
                await _rendererModule.InvokeAsync<string>("defaultRenderer")))
            return await JS.InvokeAsync<bool>("game.init", "game-canvas", _bridge, _modelsRef,
                _environment!.Id, _environment.Terrain, definition, profile);

        try
        {
            _interiorGraphics = await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
            _interiorHost = DotNetObjectReference.Create(new GraphicsHost(_bridge!.Value));
            var authoredScene = JsonSerializer.Serialize(definition, EnvironmentJson.Default.SceneSettings);
            var body = profile is null ? "" : JsonSerializer.Serialize(profile, Ultima.Terrain.PlayerBodyJson.Default.HumanoidProfile);
            await _interiorGraphics.InvokeVoidAsync("startHost", "game-canvas", _interiorHost, _bridge,
                _environment!.Id, 0, null, authoredScene, body, _environment.MechanicsJson(),
                _environment.TerrainJson(), _environment.ContentJson());
            return true;
        }
        catch (JSException error)
        {
            Console.WriteLine($"[Graphics] {error.Message}. Usando Babylon com WebGL.");
            await DisposeInteriorGraphicsAsync();
            // A transferred canvas is unavailable to another renderer in the same page.
            Navigation.NavigateTo(Navigation.GetUriWithQueryParameters(new Dictionary<string, object?>
                { ["renderer"] = "babylon", ["gpu"] = "0" }), forceLoad: true, replace: true);
            return false;
        }
    }

    private ValueTask RegisterEnvironmentModelAsync(string json) => _interiorGraphics is { } renderer
        ? renderer.InvokeVoidAsync("world", "models", json)
        : JS.InvokeVoidAsync("game.models.register", json, false);

    private async ValueTask DisposeInteriorGraphicsAsync()
    {
        if (_interiorGraphics is { } module)
        {
            _interiorGraphics = null;
            try { await module.InvokeVoidAsync("stop"); }
            catch (JSDisconnectedException) { }
            await module.DisposeAsync();
        }
        _interiorHost?.Dispose();
        _interiorHost = null;
    }
}
