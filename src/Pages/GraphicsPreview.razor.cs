using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Sufficit.Graphics;
using Sufficit.Graphics.Formats.Gltf;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Pages;

public partial class GraphicsPreview : IAsyncDisposable
{
    // Player-facing names of the packaged assets; an asset missing here shows its catalog id.
    private static readonly Dictionary<string, string> Labels = new(StringComparer.Ordinal)
    {
        ["flora.pine"] = "Pinheiro", ["flora.fern"] = "Samambaia", ["flora.flowers"] = "Flores", ["flora.mushroom"] = "Cogumelo",
        ["prop.stump"] = "Toco", ["prop.log"] = "Tronco caído", ["rock.boulder2"] = "Rocha", ["scenery.bush"] = "Arbusto",
        ["scenery.grass2"] = "Capim", ["prop.barrel"] = "Barril", ["flora.peach"] = "Pessegueiro", ["flora.persimmon"] = "Caquizeiro",
        ["flora.ipe-yellow"] = "Ipê-amarelo", ["flora.ipe-pink"] = "Ipê-rosa",
        ["flora.lotus"] = "Lótus", ["prop.moon-gate"] = "Portal", ["prop.gate-pier"] = "Pilar de pedra", ["prop.pagoda"] = "Pagode",
        ["prop.stone-lantern"] = "Lanterna de pedra", ["fauna.koi"] = "Carpa", ["fauna.crane"] = "Grou", ["fauna.deer"] = "Cervo",
    };
    private const string FirstModel = "flora.pine";

    private static readonly WebGpuViewOptions Options = new() { SampleCount = 1, ShadowMapSize = 512 };

    private readonly CancellationTokenSource _lifetime = new();
    private (string Id, string Label)[] _catalog = [];
    private Scene? _scene;
    private string? _selected;
    private bool _loading;
    private bool _error;
    private bool _webGl;
    private bool _webGlError;
    private ElementReference _canvas;
    private Task<IJSObjectReference>? _webGlModule;
    private byte[]? _verifiedBytes;
    private byte[]? _submittedBytes;

    [Inject] private HttpClient Http { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    protected override Task OnInitializedAsync() => SelectAsync(FirstModel);

    private async Task SelectAsync(string id)
    {
        var cancellation = _lifetime.Token;
        _loading = true;
        _error = false;
        try
        {
            using var catalog = JsonDocument.Parse(await Http.GetByteArrayAsync("assets/assets.json", cancellation));
            var assets = catalog.RootElement.GetProperty("assets").EnumerateArray().ToArray();
            // Every packaged asset of the game catalog can be previewed, in catalog order.
            _catalog = assets.Select(entry => entry.GetProperty("id").GetString()!)
                .Select(asset => (asset, Labels.GetValueOrDefault(asset, asset))).ToArray();
            var asset = assets.Single(entry => entry.GetProperty("id").GetString() == id);
            var expected = asset.GetProperty("sha256").GetString();
            // Select only packaged assets. Key the request by the catalog checksum and validate before decoding.
            var bytes = await Http.GetByteArrayAsync($"assets/{id}.glb?h={expected}", cancellation);
            if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(bytes)), expected, StringComparison.Ordinal))
                throw new InvalidDataException("The asset checksum differs from the game catalog.");

            cancellation.ThrowIfCancellationRequested();
            var scene = GltfReader.Read(bytes);
            // Facts describe the asset alone, before the preview adds its water surface.
            _details = Describe(scene);
            ClearHighlight();
            _picked = null;
            _canopy = HasWindResponse(id) ? new PreviewCanopy(scene, !_webGl) : null;
            if (!_webGl) PrepareWeatherScene(scene, id);
            _verifiedBytes = bytes;
            _selected = id;
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or
            InvalidDataException or InvalidOperationException or KeyNotFoundException or GltfException)
        {
            _error = true;
        }
        finally { _loading = false; }
    }

    private void UseWebGl(WebGpuAvailability _)
    {
        _webGl = true;
        _scene = null;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_webGl || _verifiedBytes is not { } bytes || ReferenceEquals(bytes, _submittedBytes)) return;
        _submittedBytes = bytes;
        var cancellation = _lifetime.Token;
        try
        {
            // Version the module when the arguments passed to the fallback change.
            _webGlModule ??= JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-preview-webgl.mjs?v=canopy-weather").AsTask();
            var module = await _webGlModule;
            cancellation.ThrowIfCancellationRequested();
            await module.InvokeVoidAsync("show", cancellation, _canvas, bytes, _lightIndicator, HasWindResponse(_selected), _wind, _water, _rain,
                _canopy?.FallbackShapes, _canopy?.FallbackContacts);
            if (ReferenceEquals(bytes, _submittedBytes) && _webGlError)
            {
                _webGlError = false;
                StateHasChanged();
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
        catch (JSException) when (!cancellation.IsCancellationRequested && ReferenceEquals(bytes, _submittedBytes))
        {
            _webGlError = true;
            StateHasChanged();
        }
        catch (JSException) when (cancellation.IsCancellationRequested || !ReferenceEquals(bytes, _submittedBytes)) { }
    }

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        await DisposeLightIndicatorAsync();
        if (_webGlModule is null) return;
        try
        {
            await using var module = await _webGlModule;
            await module.InvokeVoidAsync("dispose", _canvas);
        }
        catch (JSException) { }
    }
}
