using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The scene lights a fixed world instant so captures compare (?at=<epoch ms>, a summer noon by default).
    private static readonly long Noon = new DateTimeOffset(2026, 12, 21, 15, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();

    /// <summary>World instant the sky and sun follow, in Unix milliseconds.</summary>
    internal double WorldEpochMs { get; set; } = Noon;

    // The lighting frame is calibrated for Babylon.js, whose intensities are unitless. These scales map it onto the
    // PBR renderer, fitted with the light-parity scenario: the grass left of the path measures 0.267 at a summer noon
    // and 0.095 at night here against 0.263 and 0.095 in Babylon.js. With an environment map the renderer takes its
    // ambient light from it, so the hemisphere scale has no visible effect.
    // ?light=sun,hemisphere,environment,gamma overrides them while calibrating; the gamma exponent stayed at 1 because
    // the same linear scales fit day and night.
    internal double SunScale { get; set; } = 1.65;
    internal double HemisphereScale { get; set; } = .55;
    internal double EnvironmentScale { get; set; } = .25;
    internal double LightGamma { get; set; } = 1;

    private bool _projectedShadows = true;
    private int _ambientPercent = 100, _occlusionPercent;

    private readonly WorldLighting _lighting = new();
    private readonly double[] _light = new double[WorldLighting.FrameSize];

    // Maps the engine's lighting frame onto the renderer: sun direction, colour and intensity, sky and fog.
    private void ApplyLighting(double now, double delta)
    {
        if (_renderer is null) return;
        // Fixed instant for captures; once the page anchors the world clock (SyncWorldTime) the sky follows it.
        _lighting.Advance(now, double.IsFinite(_epochAnchor) ? WorldEpochMs + now - _epochAnchor : WorldEpochMs, 16, 0, 0, _light);
        ApplyWeather(delta);
        if (_light[WorldLighting.Changed] == 0) return;
        var lighting = _renderer.Lighting;
        const int sky = WorldLighting.Sky;
        lighting.SunDirection = -ToGraphics(_light[sky], _light[sky + 1], _light[sky + 2]);
        lighting.SunColor = new((float)_light[WorldLighting.SunDiffuse], (float)_light[WorldLighting.SunDiffuse + 1],
            (float)_light[WorldLighting.SunDiffuse + 2]);
        lighting.SunIntensity = (float)(Math.Pow(_light[WorldLighting.SunIntensity], LightGamma) * SunScale);
        lighting.HemisphereIntensity = (float)(Math.Pow(_light[WorldLighting.Hemisphere], LightGamma) * HemisphereScale * _ambientPercent / 100);
        lighting.EnvironmentIntensity = (float)(Math.Pow(_light[WorldLighting.Environment], LightGamma) * EnvironmentScale * _ambientPercent / 100);
        lighting.SkyColor = new(.62f, .72f, .86f);
        lighting.GroundColor = new(.32f, .30f, .24f);
        lighting.Shadows = _projectedShadows && _light[WorldLighting.Shadows] > 0;
        // The Babylon.js standard profile has no SSAO, and the library's ambient occlusion took 4.9 of 9.5 GPU ms at
        // 1280 × 720 on an integrated GPU (checkpoint 2), so the standard profile keeps the default at zero.
        lighting.AmbientOcclusion = _occlusionPercent / 100f;
        lighting.Background = new((float)_light[WorldLighting.FogColor], (float)_light[WorldLighting.FogColor + 1],
            (float)_light[WorldLighting.FogColor + 2]);
        // The renderer draws its default sun only while the scene has no light at all, and the lanterns are lights: with
        // the garden's lanterns placed, day lost its sun and its shadows. The sun also travels as a light of the scene,
        // with the same direction, colour and intensity, so the shader receives the record it was calibrated with.
        PlaceSun(lighting.SunDirection, lighting.SunColor, lighting.SunIntensity);
    }

    private Node? _sun;

    // The sun as a directional light node of the scene: the renderer reads its travel direction from the node's local -Z.
    private void PlaceSun(Vector3 travel, Vector3 color, float intensity)
    {
        if (_sun is null) Scene.Add(_sun = new Node("sun") { Light = new Light { Name = "sun", Kind = LightKind.Directional } });
        _sun.Rotation = WorldSun.Rotation(travel);
        _sun.Light!.Color = color;
        _sun.Light.Intensity = intensity;
        _sun.Visible = intensity > 0;
    }
}
