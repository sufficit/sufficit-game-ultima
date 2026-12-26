using Sufficit.Graphics.WebGpu;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const float BloomStrength = .05f;
    private float _minimumScale = -1;
    private int _bloomPercent = 100;

    /// <summary>The effects in use, for the measurement probe.</summary>
    internal GraphicsFeatures Features { get; private set; } = GraphicsFeatures.Standard;

    private bool Has(GraphicsFeatures feature) => (Features & feature) != 0;

    private void ApplyFeatures(GraphicsFeatures features)
    {
        Features = features;
        if (!Has(GraphicsFeatures.Grass)) ClearGrass();
        _footprints?.Show(Has(GraphicsFeatures.Footprints));
        if (!Has(GraphicsFeatures.Footprints)) ClearStepEffects();
        if (_renderer is not { } renderer) return;
        renderer.Lighting.Bloom = Has(GraphicsFeatures.Bloom) ? BloomStrength * _bloomPercent / 100 : 0;
        // The renderer reads these settings every frame: a floor of 1 keeps the scene at its full resolution.
        if (renderer.Quality.DynamicResolution is not { } resolution) return;
        if (_minimumScale < 0) _minimumScale = resolution.MinScale;
        resolution.MinScale = Has(GraphicsFeatures.DynamicResolution) ? _minimumScale : resolution.MaxScale;
    }
}
