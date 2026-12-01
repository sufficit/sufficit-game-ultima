using Sufficit.Graphics;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The game scene drawn with Sufficit.Graphics (docs/PLAN-GRAPHICS-RENDERER.md): the engine's terrain chunks, a
/// player marker moved by the engine, the game camera and the engine's lighting. One host drives it: the rendering
/// worker by default, or the Blazor page on the main thread.
/// </summary>
internal sealed partial class GraphicsGameScene
{
    private const int ChunkRadius = 2;

    /// <summary>Renderer options shared by both hosts; <paramref name="gpuTiming"/> measures GPU time per pass.</summary>
    internal static WebGpuViewOptions OptionsFor(bool gpuTiming) =>
        new() { SampleCount = 1, ShadowMapSize = 1024, Ground = false, GpuTiming = gpuTiming };

    private WebGpuRenderer? _renderer;
    private double _now;

    internal GraphicsGameScene()
    {
        // This scene drives the engine directly: the Babylon.js game loop does not run alongside it.
        BrowserExports.Reset(false);
        BrowserExports.ConfigurePlayer("null");
        Scene = TerrainScene(new TerrainSurface(), ChunkRadius, out var triangles);
        Triangles = triangles;
        AddPlayer(Scene);
        _lighting.SetWeather(WorldWeather.Find("clear"), immediate: true);
    }

    internal Scene Scene { get; }

    internal int Triangles { get; }

    internal void Attach(WebGpuRenderer renderer) => _renderer = renderer;

    /// <summary>Advances movement, camera and light by <paramref name="delta"/> seconds before a frame.</summary>
    internal void Advance(double delta)
    {
        delta = Math.Clamp(delta, 0, .05);
        _now += delta * 1000;
        MovePlayer(delta);
        AdvanceCamera(delta);
        ApplyLighting(_now);
    }
}
