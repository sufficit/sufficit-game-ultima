using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Browser;
using Ultima.Environments;
using Ultima.Models.Core;

namespace Ultima.Pages;

public partial class EnvironmentBrowser
{
    private IJSObjectReference? _interiorGraphics;
    private DotNetObjectReference<GraphicsHost>? _interiorHost;

    private async Task<bool> StartEnvironmentAsync(SceneSettings definition, HumanoidProfile? profile)
    {
        var renderer = System.Web.HttpUtility.ParseQueryString(new Uri(Navigation.Uri).Query).Get("renderer");
        if (renderer != "graphics")
            return await JS.InvokeAsync<bool>("game.init", "game-canvas", _bridge, _modelsRef,
                _environment!.Id, _environment.Terrain, definition, profile);

        try
        {
            _interiorGraphics = await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
            _interiorHost = DotNetObjectReference.Create(new GraphicsHost(_bridge!.Value));
            var authoredScene = JsonSerializer.Serialize(definition, EnvironmentJson.Default.SceneSettings);
            await _interiorGraphics.InvokeVoidAsync("startHost", "game-canvas", _interiorHost, _bridge,
                _environment!.Id, 1, null, authoredScene);
            if (profile is not null)
                await _interiorGraphics.InvokeVoidAsync("world", "profile",
                    JsonSerializer.Serialize(profile, Ultima.Terrain.PlayerBodyJson.Default.HumanoidProfile));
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
