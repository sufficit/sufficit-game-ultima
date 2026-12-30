using System.Runtime.Versioning;
using Sufficit.Graphics;
using Sufficit.Graphics.WebGpu;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The game scene drawn with Sufficit.Graphics (docs/PLAN-GRAPHICS-RENDERER.md): the engine's terrain chunks, a
/// player marker moved by the engine, the game camera and the engine's lighting. One host drives it: the rendering
/// worker by default, or the Blazor page on the main thread.
/// </summary>
// Browser only, like BrowserExports it drives: the types it uses (GraphicsCharacterRig, the player helpers and the
// cast skins) carry the same declaration.
[SupportedOSPlatform("browser")]
internal sealed partial class GraphicsGameScene
{
    /// <summary>Renderer options shared by both hosts; <paramref name="gpuTiming"/> measures GPU time per pass.</summary>
    internal static WebGpuViewOptions OptionsFor(bool gpuTiming, bool castScene = false,
        GraphicsFeatures features = GraphicsFeatures.Standard) =>
        new()
        {
            SampleCount = castScene || features.HasFlag(GraphicsFeatures.Multisampling) ? 4 : 1, ShadowMapSize = 1024, Ground = false, GpuTiming = gpuTiming,
            // Opening waited 3.3 s for every image to decode; the world now draws at once and each texture replaces its stand-in.
            ProgressiveTextures = true,
            // Under sustained frame pressure the scene and its canvas shrink down to half per axis, so the output pass
            // gets cheaper too; far shadow cascades take turns and distant animated casters drop out.
            // A 40 fps target left a GPU at 18 ms on a 60 Hz display, where every late frame stays on screen twice as long.
            // HoldRefresh shrinks once frames run 6% over the target and tries a larger scale only while the pace holds.
            // Faster displays still aim for at least 60 fps.
            DynamicResolution = new() { TargetFrameTime = 1000.0 / 60, HoldRefresh = true, Step = .0625f, MinScale = .5f, MinPixelRatio = .4f },
            ShadowCascadeInterval = features.HasFlag(GraphicsFeatures.LightShadows) ? 2 : 1, ShadowLightStep = .1f,
            DynamicShadowDistance = features.HasFlag(GraphicsFeatures.LightShadows) ? 30 : 0, LocalShadowTaps = 4,
            // The fog is marched per pixel in the output pass, which took 26 of 34 ms on an Intel gen-9 GPU. The game's
            // fog is nearly uniform with height, so the fewest steps the library accepts are enough.
            FogSteps = features.HasFlag(GraphicsFeatures.LightFog) ? 8 : 32,
            // Half resolution marches one pixel in four and rebuilds the others following the depth.
            FogScale = features.HasFlag(GraphicsFeatures.LightFog) ? 2 : 1
        };

    private WebGpuRenderer? _renderer;
    private double _now;

    private readonly SceneSettings? _interior;

    // The world and the player this scene draws. The ground is read through the session because a reset replaces it.
    private readonly WorldSession _world;
    private readonly PlayerSession _playerSession;
    // Kept once: passing the instance method itself would allocate a delegate on every call.
    private readonly Func<double, double, double> _groundHeight;

    internal GraphicsGameScene(WorldSession world, PlayerSession player, SceneSettings? interior = null)
    {
        (_world, _playerSession) = (world, player);
        _groundHeight = GroundHeight;
        _library = new() { Dress = DressModelAsync };
        // This scene drives the engine directly: the Babylon.js game loop does not run alongside it.
        _interior = interior;
        _world.ResetGround(interior is not null);
        player.ResetRemotes();
        _packet = player.ConfigureProfile("null", world.Ground.Surface);
        Scene = new Scene { Name = "ultima-terrain" };
        if (interior is null) FillTerrain();
        else ResetInteriorPose(interior);
        if (interior is null || interior.Walk is not null) AddPlayer(Scene);
        _lighting.SetWeather(WorldWeather.Find("clear"), immediate: true);
    }

    internal Scene Scene { get; }

    internal void Attach(WebGpuRenderer renderer)
    {
        _renderer = renderer;
        if (_interior is { } interior) ApplyInteriorLighting(renderer.Lighting, interior.Background);
        // Babylon.js casts shadows from the sun only; the renderer's default cube shadows from the two strongest garden
        // lanterns darkened everything within their reach (the capture of 2026-12-19).
        else renderer.Lighting.PointShadows = 0;
    }

    /// <summary>Advances movement, camera and light by <paramref name="delta"/> seconds before a frame.</summary>
    internal void Advance(double delta)
    {
        if (!_stepped) AdvanceFrame(delta);
    }

    private void AdvanceFrame(double delta)
    {
        delta = WorldFramePace.Step(delta);
        _now += delta * 1000;
        _tickFrames++;
        RecordFrame();
        _frameParts.Begin();
        if (_interior is null) SyncObstacles();
        MovePlayer(delta);
        _frameParts.Mark(PartPlayer);
        MoveRemotes(delta);
        PosePlayerSkin(delta);
        HoldCarry();
        MoveWanderer(delta);
        AnimateGuardian(delta);
        _frameParts.Mark(PartCharacters);
        if (_interior is null)
        {
            // A chunk still being painted stays in the painter; without one, the frame built a whole chunk.
            _terrainParts.Begin();
            var builtChunk = StreamTerrain() && _painter.Chunk is null;
            _terrainParts.Mark(WorldChunkPainter.BuildPart);
            _terrainParts.End();
            _frameParts.Mark(PartTerrain);
            if (Has(GraphicsFeatures.Grass)) StreamGrass(hold: builtChunk);
            _frameParts.Mark(PartGrass);
            if (Has(GraphicsFeatures.Footprints))
            {
                AdvanceFootprints(delta);
                AdvanceShrubs(delta);
            }
            AdvanceRainSplashes();
            AdvanceWater(delta);
            SwimFish();
            AdvanceFallingFlowers(delta);
            _frameParts.Mark(PartEffects);
        }
        AdvanceCamera(delta);
        _frameParts.Mark(PartCamera);
        AdvanceCrowd(delta);
        AdvanceCastStrands(delta);
        _frameParts.Mark(PartCrowd);
        if (_interior is null) PlaceSky();
        _frameParts.Mark(PartLight);
        PlaceLabels();
        PlaceCastTasks();
        TurnMapLabels();
        PlaceCastLinks();
        _frameParts.Mark(PartLabels);
        UpdateLanterns();
        if (_interior is null) ApplyLighting(_now, delta);
        _frameParts.Mark(PartLight);
        _frameParts.End();
    }
}
