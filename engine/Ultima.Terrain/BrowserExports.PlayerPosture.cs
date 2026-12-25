using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] PostureFrame = new double[PlayerPosture.ChannelCount];

    [JSExport]
    internal static void ResetPlayerPosture()
    {
        _player.ResetPosture(WorldCarry.JumpScale(_player.Carry.Effort));
        Array.Clear(PostureFrame);
    }

    [JSExport]
    internal static double[] AdvancePlayerPosture(double x, double z, double support, double delta, double phase, double weight,
        bool hasTunnels)
    {
        var feet = _player.Posture.FeetAt(support);
        var ceiling = !_player.Posture.NeedsJumpCeiling ? double.PositiveInfinity
            : hasTunnels && _world.Ground.Volumes.Near(x, z) ? support : _player.Movement.JumpCeiling(x, z, feet);
        var landing = _player.Posture.HasElevatedFeet ? _player.Ledge.Landing : double.NegativeInfinity;
        if (_player.Movement.Speed > .05) _player.Posture.StopDancing();
        // A request on the ground probes the slope behind the player. The ledge jump keeps the travel of its last
        // grounded step: the probe would now sample the floor below the edge.
        PlayerJumpApproach approach = !_player.Posture.JumpPending ? default
            : _player.Posture.Airborne ? _player.Movement.LedgeJumpApproach()
            : _player.Movement.JumpApproach(x, z, support, _player.Posture.HasElevatedFeet, _world.Ground.Surface, _world.Ground.Volumes, hasTunnels);
        var poweredFlight = _player.Posture.PoweredFlight;
        var wasAirborne = _player.Posture.Airborne;
        _player.Posture.Advance(PostureFrame, support, ceiling, delta, phase, weight, landing, approach);
        if (wasAirborne && !_player.Posture.Airborne) _player.Feet.TouchDown(poweredFlight);
        _player.Movement.SetAirborne(_player.Posture.Airborne);
        _player.Movement.SpeedScale = _player.Posture.SpeedScale;
        return PostureFrame;
    }

    [JSExport]
    internal static void ClearPlayerInput(bool keepPad)
    {
        _player.Input.Clear(keepPad);
        _player.Posture.CancelJumpInput();
    }

    internal static bool ApplyPlayerInputKey(string code, bool down, bool canJump = false)
        => HandlePostureKey(code, down, canJump) || _player.Input.SetKey(code, down);

    private static bool HandlePostureKey(string code, bool down, bool canJump = false)
    {
        if (code is not ("Space" or "KeyC" or "KeyX" or "KeyZ" or "KeyF" or "KeyG" or "KeyH")) return false;
        if (!(_player.Movement.NaturalGait || (canJump && code == "Space")) || (!down && code != "Space")) return true;
        if ((_player.Carry.Active || DragActive) && code is "KeyX" or "KeyZ" or "KeyF" or "KeyG" or "KeyH") return true;
        if (DragActive && code == "Space" && down && _player.Posture.Target != PlayerPosture.Kind.Fallen) return true;
        if (code == "KeyH")
        {
            _player.Posture.StopDancing();
            _player.AuthoredLayers.Gestures.Next();
            return true;
        }
        if (code == "Space")
        {
            var fallen = _player.Posture.Target == PlayerPosture.Kind.Fallen;
            _player.Posture.SetJumpInput(down);
            if (fallen && _player.Posture.Target == PlayerPosture.Kind.Standing)
            {
                _player.Balance.ResetDynamics();
                _player.LimbPendulums.Reset();
            }
        }
        else _player.Posture.Toggle(code switch
        {
            "KeyC" => PlayerPosture.Kind.Crouching,
            "KeyX" => PlayerPosture.Kind.Crawling,
            "KeyZ" => PlayerPosture.Kind.Lying,
            "KeyG" => PlayerPosture.Kind.Dancing,
            _ => PlayerPosture.Kind.Sitting
        });
        _player.Movement.SpeedScale = _player.Posture.SpeedScale;
        return true;
    }
}
