using System.Diagnostics;
using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.WebGpu;
using Ultima.Terrain;

namespace Ultima.Pages;

/// <summary>
/// Spike of the game scene drawn with Sufficit.Graphics: the engine's terrain chunks, lit by the
/// engine's sky and weather (<see cref="WorldLighting"/>). See docs/PLAN-GRAPHICS-RENDERER.md.
/// </summary>
public partial class GraphicsGame
{
    private const int ChunkRadius = 2;
    private static readonly WebGpuViewOptions Options = new() { SampleCount = 1, ShadowMapSize = 1024, Ground = false };

    private readonly WorldLighting _lighting = new();
    private readonly double[] _light = new double[WorldLighting.FrameSize];
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<double> _frameTimes = [];
    private Scene? _scene;
    private WebGpuRenderer? _renderer;
    private int _triangles;
    private double _buildMs;
    private double _lastFrame;
    private int _placedFrames;
    private string? _unavailable;

    protected override void OnInitialized()
    {
        var build = Stopwatch.StartNew();
        // The page drives the engine directly: the game loop is not running here.
        BrowserExports.Reset(false);
        BrowserExports.ConfigurePlayer("null");
        _scene = TerrainScene(new TerrainSurface(), ChunkRadius, out _triangles);
        AddPlayer(_scene);
        _buildMs = build.Elapsed.TotalMilliseconds;
        _lighting.SetWeather(WorldWeather.Find("clear"), immediate: true);
    }

    private Task ReadyAsync(WebGpuRenderer renderer)
    {
        _renderer = renderer;
        return Task.CompletedTask;
    }

    private ValueTask UpdateFrame(double seconds)
    {
        var now = _clock.Elapsed.TotalMilliseconds;
        var delta = _lastFrame > 0 ? Math.Min(.05, (now - _lastFrame) / 1000) : 0;
        if (_lastFrame > 0 && _frameTimes.Count < 600) _frameTimes.Add(now - _lastFrame);
        _lastFrame = now;
        MovePlayer(delta);
        FollowPlayer(_placedFrames++ < 60);
        ApplyLighting(now);
        return ValueTask.CompletedTask;
    }

    // The spike lights the scene at a fixed noon so captures compare; the game uses the world clock.
    private static readonly long Noon = new DateTimeOffset(2026, 12, 21, 15, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

    // The lighting frame is calibrated for Babylon.js, whose intensities are unitless. These scales
    // map it onto the PBR renderer; first pass against the Babylon.js look, see the plan.
    private const double SunScale = 2.4, HemisphereScale = .55, EnvironmentScale = .35;

    // Maps the engine's lighting frame onto the renderer: sun direction, colour and intensity, sky and fog.
    private void ApplyLighting(double now)
    {
        if (_renderer is null) return;
        _lighting.Advance(now, Noon, 16, 0, 0, _light);
        if (_light[WorldLighting.Changed] == 0) return;
        var lighting = _renderer.Lighting;
        var sky = WorldLighting.Sky;
        lighting.SunDirection = -ToGraphics(_light[sky], _light[sky + 1], _light[sky + 2]);
        lighting.SunColor = new((float)_light[WorldLighting.SunDiffuse], (float)_light[WorldLighting.SunDiffuse + 1],
            (float)_light[WorldLighting.SunDiffuse + 2]);
        lighting.SunIntensity = (float)(_light[WorldLighting.SunIntensity] * SunScale);
        lighting.HemisphereIntensity = (float)(_light[WorldLighting.Hemisphere] * HemisphereScale);
        lighting.EnvironmentIntensity = (float)(_light[WorldLighting.Environment] * EnvironmentScale);
        lighting.SkyColor = new(.62f, .72f, .86f);
        lighting.GroundColor = new(.32f, .30f, .24f);
        lighting.Shadows = _light[WorldLighting.Shadows] > 0;
        lighting.Background = new((float)_light[WorldLighting.FogColor], (float)_light[WorldLighting.FogColor + 1],
            (float)_light[WorldLighting.FogColor + 2]);
    }

    private void Unavailable(WebGpuAvailability availability) => _unavailable = availability.ToString();

    // Median and 95th percentile of the frame interval, in milliseconds, for the spike measurements.
    internal (double Median, double P95, int Frames) FrameSummary()
    {
        if (_frameTimes.Count == 0) return (0, 0, 0);
        var sorted = _frameTimes.Order().ToArray();
        return (sorted[sorted.Length / 2], sorted[(int)(sorted.Length * .95)], sorted.Length);
    }
}
