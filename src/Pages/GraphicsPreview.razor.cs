using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Sufficit.Graphics;
using Sufficit.Graphics.Formats.Gltf;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Pages;

public partial class GraphicsPreview : IDisposable
{
    private static readonly (string Id, string Label)[] Models =
        [("flora.pine", "Pinheiro"), ("flora.fern", "Samambaia"), ("prop.stump", "Toco")];

    private static readonly WebGpuViewOptions Options = new() { SampleCount = 1, ShadowMapSize = 512 };

    private readonly CancellationTokenSource _lifetime = new();
    private Scene? _scene;
    private string? _selected;
    private bool _loading;
    private bool _error;

    [Inject] private HttpClient Http { get; set; } = default!;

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
            _scene = GltfReader.Read(bytes);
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

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
