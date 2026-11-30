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
    private static readonly (string Id, string Label)[] Models =
        [("flora.pine", "Pinheiro"), ("flora.fern", "Samambaia"), ("prop.stump", "Toco")];

    private static readonly WebGpuViewOptions Options = new() { SampleCount = 1, ShadowMapSize = 512 };

    private readonly CancellationTokenSource _lifetime = new();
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

    protected override Task OnInitializedAsync() => SelectAsync(Models[0].Id);

    private async Task SelectAsync(string id)
    {
        var cancellation = _lifetime.Token;
        _loading = true;
        _error = false;
        try
        {
            using var catalog = JsonDocument.Parse(await Http.GetByteArrayAsync("assets/assets.json", cancellation));
            var asset = catalog.RootElement.GetProperty("assets").EnumerateArray()
                .Single(entry => entry.GetProperty("id").GetString() == id);
            var expected = asset.GetProperty("sha256").GetString();
            // Select only packaged assets. Key the request by the catalog checksum and validate before decoding.
            var bytes = await Http.GetByteArrayAsync($"assets/{id}.glb?h={expected}", cancellation);
            if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(bytes)), expected, StringComparison.Ordinal))
                throw new InvalidDataException("The asset checksum differs from the game catalog.");

            cancellation.ThrowIfCancellationRequested();
            if (!_webGl) PrepareWeatherScene(GltfReader.Read(bytes), id);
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
            _webGlModule ??= JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-preview-webgl.mjs?v=weather").AsTask();
            var module = await _webGlModule;
            cancellation.ThrowIfCancellationRequested();
            await module.InvokeVoidAsync("show", cancellation, _canvas, bytes, _lightIndicator, _selected, _wind, _water, _rain);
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
