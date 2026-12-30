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

    /// <summary>
    /// How the engine's light maps onto the renderer; ?light=sun,hemisphere,environment,gamma overrides it while calibrating.
    /// </summary>
    internal WorldLightScale LightScale { get; set; } = WorldLightScale.Fitted;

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
        lighting.SunIntensity = LightScale.SunOf(_light);
        lighting.HemisphereIntensity = LightScale.HemisphereOf(_light, _ambientPercent);
        lighting.EnvironmentIntensity = LightScale.EnvironmentOf(_light, _ambientPercent);
        lighting.SkyColor = WorldSky.SkyTint;
        lighting.GroundColor = WorldSky.GroundTint;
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
