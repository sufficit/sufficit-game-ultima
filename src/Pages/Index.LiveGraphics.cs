using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Ultima.Pages;

public partial class Index
{
    private bool _graphicsOpen;
    private int _materialLevelAtBoot, _switchesAtBoot;
    private LiveGraphicsSettings _liveGraphics = LiveGraphicsSettings.Default;

    private async Task LoadLiveGraphicsAsync()
    {
        var saved = await JS.InvokeAsync<string?>("game.browser.read", LiveGraphicsSettings.StorageKey);
        var legacy = await JS.InvokeAsync<string?>("game.browser.read", "ultima.grass-density");
        _liveGraphics = LiveGraphicsSettings.Read(saved, legacy);
        _materialLevelAtBoot = _liveGraphics.Level(GraphicsLevel.Materials);
        _switchesAtBoot = _liveGraphics.ReloadSwitches;
    }

    private async Task OpenGraphicsAsync()
    {
        _statusExpanded = _panelOpen = _menuOpen = false;
        _graphicsOpen = true;
        await SetFrozen(true);
    }

    private Task DismissGraphicsAsync() => _graphicsOpen ? CloseGraphicsAsync() : Task.CompletedTask;

    private async Task CloseGraphicsAsync()
    {
        _graphicsOpen = false;
        await SetFrozen(false);
    }

    private async Task<bool> ApplyLiveGraphicsAsync(LiveGraphicsSettings settings)
    {
        var applied = _graphicsHost is null
            ? await JS.InvokeAsync<bool>("game.graphics.apply", (object)settings.ToInterop())
            : await _graphicsModule!.InvokeAsync<bool>("applyGraphicsOptions", settings.ViewportScale, settings.GraphicsRendererLevels());
        if (!applied)
            throw new InvalidOperationException("The renderer is not ready.");

        _liveGraphics = settings;
        StateHasChanged();
        return await JS.InvokeAsync<bool>("game.browser.savePreference", LiveGraphicsSettings.StorageKey, settings.Encode());
    }

    private void ReloadGraphicsProfile() =>
        Navigation.NavigateTo(_gfxDirty ? Navigation.GetUriWithQueryParameter("gfx", (string?)null) : Navigation.Uri,
            forceLoad: true);
}
