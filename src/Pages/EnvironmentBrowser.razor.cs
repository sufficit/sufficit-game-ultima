using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Environments;

namespace Ultima.Pages;

public partial class EnvironmentBrowser : IAsyncDisposable
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private Ultima.Browser.LiveGame Live { get; set; } = default!;
    [Inject] private HttpClient Http { get; set; } = default!;
    [Inject] private Ultima.Models.ModelLoader Models { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "id")] private string? EnvironmentId { get; set; }
    private EnvironmentCatalog? _catalog;
    private EnvironmentDefinition? _environment;
    private DotNetObjectReference<GameInterop>? _bridge;
    private DotNetObjectReference<Ultima.Models.ModelsInterop>? _modelsRef;
    private bool _panelOpen, _sceneStarting, _sceneError, _disposed;
    private string _status = "", _station = "";

    private void ToggleGamePanel() => _panelOpen = !_panelOpen;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _catalog = await EnvironmentCatalog.LoadAsync(Http, CancellationToken.None);
            _environment = _catalog.Environments.FirstOrDefault(environment => environment.Id == EnvironmentId && environment.Scene is not null);
            _station = _environment?.Scene?.Stations.FirstOrDefault()?.Id ?? "";
            if (EnvironmentId is not null && _environment is null) _status = "Ambiente indisponível.";
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidDataException)
        {
            _status = "O catálogo de ambientes está indisponível.";
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _environment?.Scene is not { } definition || _sceneStarting || _bridge is not null || _sceneError) return;
        _sceneStarting = true;
        try
        {
            _bridge = DotNetObjectReference.Create(new GameInterop
            {
                NearChanged = near => SetNear(near, null),
                WandererNearChanged = near => SetNear(null, near),
                Interact = lantern => _ = InvokeAsync(InteractAsync),
                Close = () => _ = InvokeAsync(async () =>
                {
                    _panelOpen = false;
                    await CloseTalkAsync();
                    StateHasChanged();
                })
            });
            _modelsRef = DotNetObjectReference.Create(new Ultima.Models.ModelsInterop(Models));
            var profile = await Live.LoadCharacterBodyAsync(CancellationToken.None) ?? _catalog?.PlayerBody;
            if (_disposed) return;
            Models.ConfigurePlayerBody(profile, _environment.Content?.Models?.Player);
            _sceneError = !await StartEnvironmentAsync(definition, profile);
            if (!_disposed && !_sceneError && definition.Walk is not null)
            {
                // Babylon.js ignores the content of an environment and always needs the default bodies.
                var bodies = _interiorGraphics is null ? null : _environment.Content?.Models;
                List<string> modelIds = [bodies?.Player ?? Ultima.Models.ModelLoader.PlayerModelId, bodies?.Companion ?? "character.wanderer"];
                if (_interiorGraphics is not null && _environment.Mechanics?.Guide == true) modelIds.Add(bodies?.Guide ?? "character.guardian");
                foreach (var modelId in modelIds.Distinct())
                {
                    var avatar = await Models.DescribeAsync(modelId);
                    if (_disposed) return;
                    await RegisterEnvironmentModelAsync(avatar);
                }
                await JS.InvokeVoidAsync("game.net.init", _bridge, _environment.Id);
            }
            if (!_disposed && !_sceneError && definition.Cast is not null) await JS.InvokeVoidAsync("game.activateCast");
        }
        catch (JSException) { _sceneError = true; }
        finally { _sceneStarting = false; }
        if (!_disposed) StateHasChanged();
    }

    private void ShowCatalog() => Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("id", (string?)null), forceLoad: true);

    private void Open(EnvironmentDefinition environment)
    {
        if (environment.Scene is not null)
        {
            Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("id", environment.Id), forceLoad: true);
            return;
        }

        var isDefault = environment.Id == _catalog?.DefaultEnvironment;
        var parameters = new Dictionary<string, object?> { ["id"] = null, ["world"] = isDefault ? null : environment.Id };
        if (!isDefault)
        {
            parameters["live"] = "0";
            parameters["rede"] = "0";
        }
        var query = new Uri(Navigation.GetUriWithQueryParameters(parameters)).Query;
        Navigation.NavigateTo(Navigation.BaseUri + query, forceLoad: true);
    }

    private Task CycleCameraViewAsync() => JS.InvokeVoidAsync("game.cycleCameraView").AsTask();

    private async Task SelectStationAsync(string id)
    {
        _station = id;
        if (_bridge is not null && !_sceneError)
            await JS.InvokeVoidAsync("game.selectStation", id);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        await DisposeInteriorGraphicsAsync();
        // The module asked for the deployment's default renderer outlives the scene changes; it goes with the page.
        try { await (_rendererModule?.DisposeAsync() ?? ValueTask.CompletedTask); }
        catch (Microsoft.JSInterop.JSDisconnectedException) { }
        _bridge?.Dispose();
        _modelsRef?.Dispose();
    }
}
