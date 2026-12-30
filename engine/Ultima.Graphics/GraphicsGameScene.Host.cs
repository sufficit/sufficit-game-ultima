using System.Diagnostics;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // What the game page needs from the scene besides the picture: the freeze during a conversation and a periodic
    // tick with the player's position, the frame rate and who is within talking distance (WorldInteraction).
    private readonly Stopwatch _tickClock = Stopwatch.StartNew();
    private int _tickFrames;

    // The scene may draw in a worker, whose frames the page cannot time: the interval is taken here.
    private readonly WorldFramePace _framePace = new();
    private long _frameStamp;

    // What Advance spends its time on; the rest of the renderer's C# time is the frame packet.
    private const int PartPlayer = 0, PartCharacters = 1, PartTerrain = 2, PartGrass = 3, PartEffects = 4, PartCamera = 5,
        PartCrowd = 6, PartLight = 7, PartLabels = 8;
    private readonly WorldFrameParts _frameParts = new("player", "characters", "terrain", "grass", "effects", "camera", "crowd", "light", "labels");

    private void RecordFrame()
    {
        var now = Stopwatch.GetTimestamp();
        if (_frameStamp != 0) _framePace.Add(Stopwatch.GetElapsedTime(_frameStamp, now).TotalMilliseconds);
        _frameStamp = now;
    }
    private double _epochAnchor = double.NaN;

    // The character the player talks to while frozen: "npc" (the Guardian), "wanderer" or none.
    private string? _partner;
    private double _guardianYaw;

    /// <summary>
    /// Freezes the player's movement while a conversation or a window is open; JSON [frozen, speaker], where the
    /// speaker (WorldCast.CompanionSpeaker, otherwise the guide) names the dialogue partner the characters turn to.
    /// </summary>
    internal void SetFrozen(string json)
    {
        using var document = JsonDocument.Parse(json);
        var values = document.RootElement;
        _sim.Frozen = values.ValueKind == JsonValueKind.Array && values.GetArrayLength() > 0 && values[0].ValueKind == JsonValueKind.True;
        var speaker = _sim.Frozen && values.GetArrayLength() > 1 && values[1].ValueKind == JsonValueKind.String ? values[1].GetString() : null;
        _partner = string.IsNullOrEmpty(speaker) ? null : speaker == WorldCast.Current.CompanionSpeaker ? "wanderer" : "npc";
        _playerSession.Movement.Stop();
        if (_sim.Frozen) _playerSession.ClearInput(true);
    }

    /// <summary>A spoken line animates its speaker's mouth; JSON [speaker, text length], WorldCast.PlayerSpeaker being the player.</summary>
    internal void Speak(string json)
    {
        using var document = JsonDocument.Parse(json);
        var values = document.RootElement;
        if (values.ValueKind != JsonValueKind.Array || values.GetArrayLength() < 2) return;
        var node = values[0].GetString() == WorldCast.Current.PlayerSpeaker ? _player : _partner == "wanderer" ? _wanderer : _partner == "npc" ? _guardian : null;
        if (node is not null && _rigs.TryGetValue(node, out var rig)) rig.Speech = Math.Clamp(values[1].GetDouble() * .038, .65, 3.2);
    }

    /// <summary>Places the player at a saved pose; JSON {x, z, ry}.</summary>
    internal void Spawn(string json)
    {
        using var document = JsonDocument.Parse(json);
        double x = Number(document.RootElement, "x"), z = Number(document.RootElement, "z"), yaw = Number(document.RootElement, "ry");
        if (!double.IsFinite(x + z + yaw) || _interior is { Walk: null } ||
            _interior is not null && !_playerSession.Movement.CanOccupyScenePosition(x, z, _world.Ground.Surface.Height(x, z))) return;
        InterruptCarry();
        _sim.Place(x, z, yaw);
        ResetPlayerJump();
        _playerSession.Movement.Stop();
        _playerSession.Camera.Reset(yaw);
        if (_interior is not null) _camera.Alpha = -Math.PI / 2 - yaw;
        PlacePlayer();
    }

    /// <summary>Returns the player to the spawn with the default camera.</summary>
    internal void ResetPlayer()
    {
        if (_interior is { } interior)
        {
            ResetInteriorPose(interior);
            PlacePlayer();
            return;
        }
        InterruptCarry();
        _sim.Place(0, 0, 0);
        ResetPlayerJump();
        _playerSession.Movement.Stop();
        _playerSession.Camera.Reset(0);
        _camera.Reset();
        PlacePlayer();
    }

    /// <summary>Anchors the world clock: the given Unix milliseconds are now, and the sky follows from here.</summary>
    internal void SyncWorldTime(string json)
    {
        if (!double.TryParse(json.Trim(), System.Globalization.CultureInfo.InvariantCulture, out var epoch) || !double.IsFinite(epoch)) return;
        (WorldEpochMs, _epochAnchor) = (epoch, _now);
        _lighting.ResetSky();
    }

    // Where the player's dialogue partner stands, NaN without one.
    private (double X, double Z) PartnerPosition() => _partner switch
    {
        "npc" => (GuideX, GuideZ),
        "wanderer" => (_companion.X, _companion.Z),
        _ => (double.NaN, double.NaN),
    };

    /// <summary>[x, y, z, frames per second, near the Guardian (0 or 1), near the companion (0 or 1)] since the last tick.</summary>
    internal double[] Tick()
    {
        var seconds = _tickClock.Elapsed.TotalSeconds;
        var fps = seconds > 0 ? _tickFrames / seconds : 0;
        _tickFrames = 0;
        _tickClock.Restart();
        return
        [
            _sim.X, PlayerRenderedHeight, _sim.Z, fps,
            _guardian is not null && WorldInteraction.Near(_sim.X, _sim.Z, GuideX, GuideZ) ? 1 : 0,
            _wanderer is not null && WorldInteraction.Near(_sim.X, _sim.Z, _companion.X, _companion.Z) ? 1 : 0,
        ];
    }
}
