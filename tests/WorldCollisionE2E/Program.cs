using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

try
{
    var scenario = args.FirstOrDefault() ?? "collision";
    if (scenario is not ("remote-performance" or "camera-performance") && args.Length > 1)
        throw new ArgumentException("Informe apenas um cenário.");
    var browserArgs = (Environment.GetEnvironmentVariable("ULTIMA_CHROMIUM_ARGS") ?? "")
        .Split(' ', StringSplitOptions.RemoveEmptyEntries);
    browserArgs = scenario switch
    {
        "remote-performance" or "camera-performance" or "browser-resources" when RemotePerformance.UsesSwiftShader => RemotePerformance.SwiftShaderArgs,
        "hud-status" when browserArgs.Length == 0 => HudStatus.DefaultBrowserArgs,
        "placement-parity" when browserArgs.Length == 0 => PlacementParity.DefaultBrowserArgs,
        "lantern-parity" when browserArgs.Length == 0 => PlacementParity.DefaultBrowserArgs,
        _ => browserArgs
    };
    using var playwright = await Playwright.CreateAsync();
    await using var browser = await playwright.Chromium.LaunchAsync(new()
    {
        ExecutablePath = Environment.GetEnvironmentVariable("ULTIMA_CHROMIUM"),
        Headless = Environment.GetEnvironmentVariable("ULTIMA_HEADED") != "1",
        Args = browserArgs
    });
    switch (scenario)
    {
        case "contact-pivot-timing":
            await ContactPivot.RunAsync(browser, profile: true);
            break;
        case "contact-pivot":
            await ContactPivot.RunAsync(browser);
            break;
        case "collision":
            var size = (Environment.GetEnvironmentVariable("ULTIMA_VIEWPORT") ?? "1200x720").Split('x');
            var page = await browser.NewPageAsync(new()
            {
                ViewportSize = new() { Width = int.Parse(size[0]), Height = int.Parse(size[1]) }
            });
            if (GraphicsRenderer) await new GraphicsCollision(page).RunAsync();
            else await new WorldCollision(page).RunAsync();
            break;
        case "outfit-posture":
            await PlayerOutfitPosture.RunAsync(browser);
            break;
        case "poses":
            await PlayerPoses.RunAsync(browser);
            break;
        case "outfit-preview":
            await PlayerOutfitPreview.RunAsync(browser);
            break;
        case "balance":
            await PlayerBalanceScenario.RunAsync(browser);
            break;
        case "skin-terrain":
            await SkinTerrain.RunAsync(browser);
            break;
        case "skin-feet":
            await SkinFootAlignment.RunAsync(browser);
            break;
        case "step":
            await ArticulatedStep.RunAsync(browser);
            break;
        case "clock":
            await new WorldClock(browser).RunAsync();
            break;
        case "backpack":
            await new Backpack(browser).RunAsync();
            break;
        case "camera-performance":
            await CameraPerformance.RunAsync(browser, args[1..]);
            break;
        case "camera-streaming":
            await CameraStreaming.RunAsync(browser);
            break;
        case "terrain-cache":
            await TerrainCache.RunAsync(browser);
            break;
        case "terrain-seams":
            await TerrainSeams.RunAsync(browser);
            break;
        case "garden":
            await Garden.RunAsync(browser);
            break;
        case "tunnel":
            await Tunnel.RunAsync(browser);
            break;
        case "world-undo":
            await WorldUndo.RunAsync(browser);
            break;
        case "graphics":
            await Graphics.RunAsync(browser);
            break;
        case "light-parity":
            await LightParity.RunAsync(browser);
            break;
        case "lantern-parity":
            await LanternParity.RunAsync(browser);
            break;
        case "placement-parity":
            await PlacementParity.RunAsync(browser);
            break;
        case "graphics-workshop":
            await GraphicsWorkshop.RunAsync(browser);
            break;
        case "graphics-resolution":
            await GraphicsResolution.RunAsync(browser);
            break;
        case "graphics-host":
            await GraphicsHostPage.RunAsync(browser);
            break;
        case "garden-mission":
            await GardenMissionPlay.RunAsync(browser);
            break;
        case "scene-first":
            await SceneFirst.RunAsync(browser);
            break;
        case "renderer-default":
            await RendererDefault.RunAsync(browser);
            break;
                case "graphics-game":
            await GraphicsGameStreaming.RunAsync(browser);
            break;
        case "desktop-benchmark":
            await DesktopBenchmark.RunAsync(browser, browserArgs);
            break;
        case "graphics-timing":
            await GraphicsTiming.RunAsync(browser);
            break;
        case "model-preview":
            await ModelPreview.RunAsync(browser);
            break;
        case "crowd":
            await Crowd.RunAsync(browser);
            break;
        case "remote-performance":
            await RemotePerformance.RunAsync(browser, args[1..]);
            break;
        case "declarative-windows":
            await DeclarativeWindows.RunAsync(browser);
            break;
        case "hud-status":
            await HudStatus.RunAsync(browser);
            break;
        case "local-preferences":
            await LocalPreferences.RunAsync(browser);
            break;
        case "browser-resources":
            await BrowserResources.RunAsync(browser);
            break;
        case "browser-services":
            await BrowserServices.RunAsync(browser);
            break;
        case "character-profile":
            await CharacterProfileBrowser.RunAsync(browser);
            break;
        case "humanoid-body":
            await HumanoidBodyBrowser.RunAsync(browser);
            break;
        case "camera-views":
            await CameraViews.RunAsync(browser);
            break;
        case "shared-environment":
            await SharedEnvironmentPresence.RunAsync(browser);
            break;
        case "garden-running-jump":
            await GardenRunningJump.RunAsync(browser);
            break;
        case "office-table-jump":
            await OfficeTableJump.RunAsync(browser);
            break;
        case "office-plant":
            await OfficePlantCollision.RunAsync(browser);
            break;
        case "office-cast":
            await OfficeCast.RunAsync(browser);
            break;
        case "office":
            await OfficeBrowser.RunAsync(browser);
            break;
        case "input-devices":
            await InputDevices.RunAsync(browser);
            break;
        case "mobile-layout":
            await MobileLayout.RunAsync(browser);
            break;
        case "guardian-turn-acceptance":
            await GuardianTurnAcceptance.RunAsync(browser);
            break;
        case "guardian-live-models":
            await GuardianLiveModels.RunAsync(browser);
            break;
        case "base-garden":
            await BaseGardenView.RunAsync(browser);
            break;
        case "hosted-guardian":
            await HostedGuardian.RunAsync(browser);
            break;
        case "guardian-cpu-tools":
            await GuardianCpuTools.RunAsync(browser);
            break;
        case "real-guardian":
            await RealGuardian.RunAsync(browser);
            break;
        case "dialog-log":
            await DialogLogLive.RunAsync(browser);
            break;
        default:
            throw new ArgumentException("Cenários disponíveis: collision, light-parity, lantern-parity, placement-parity, graphics-game, graphics-timing, desktop-benchmark, step, clock, backpack, camera-streaming, camera-performance, terrain-cache, terrain-seams, garden, tunnel, world-undo, graphics, model-preview, crowd, remote-performance, declarative-windows, hud-status, browser-services, local-preferences, mobile-layout, input-devices, dialog-log, office, office-cast, camera-views, humanoid-body, character-profile, real-guardian, hosted-guardian, guardian-turn-acceptance, guardian-cpu-tools, shared-environment.");
    }
    return 0;
}
catch (Exception failure)
{
    Console.Error.WriteLine(failure);
    return 1;
}
