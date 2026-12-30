namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine (WorldHudSample) decides and writes the world HUD's sample; the scene tells where the bodies it shows are.
    private readonly WorldHudSample _hud = new();
    private readonly List<WorldHudSample.Marker> _hudMarkers = [];

    /// <summary>The HUD sample as JSON for the page's drawing (js/world-hud.js), at the engine's tick rate.</summary>
    internal string HudSample()
    {
        if (_interior is { Walk: null }) return "";
        _hudMarkers.Clear();
        foreach (var (_, node) in _remotes.Values) _hudMarkers.Add(new(node.Translation.X, -node.Translation.Z, WorldHudSample.Player));
        if (_guardian is not null) _hudMarkers.Add(new(GuideX, GuideZ, WorldHudSample.Character));
        if (_wanderer is not null) _hudMarkers.Add(new(_companion.X, _companion.Z, WorldHudSample.Character));
        WorldHudSample.Room? room = _interior?.Walk is { } walk ? new(walk.MinX, walk.MaxX, walk.MinZ, walk.MaxZ) : null;
        return _hud.Write(_world.Ground.Surface, _sim.X, _sim.Z, _sim.Yaw, _now, WorldNowMs, _light, _hudMarkers, room);
    }
}
