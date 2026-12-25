using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static PlayerLedgeStance _ledge = new();
    private static PlayerPosture _posture = new();
    private static readonly double[] PostureFrame = new double[PlayerPosture.ChannelCount];

    [JSExport]
    internal static void ResetPlayerPosture()
    {
        _posture = new() { JumpLoadScale = WorldCarry.JumpScale(Carry.Effort) };
        AuthoredLayers.Reset();
        _outfit = new();
        _ledge = new();
        Balance.ResetDynamics();
        LimbPendulums.Reset();
        Array.Clear(PostureFrame);
        _movement.SpeedScale = 1;
        _movement.ResetAirborne();
    }

    [JSExport]
    internal static double[] AdvancePlayerPosture(double x, double z, double support, double delta, double phase, double weight,
        bool hasTunnels)
    {
        var feet = _posture.FeetAt(support);
        var ceiling = !_posture.NeedsJumpCeiling ? double.PositiveInfinity
            : hasTunnels && _ground.Volumes.Near(x, z) ? support : _movement.JumpCeiling(x, z, feet);
        var landing = _posture.HasElevatedFeet ? _ledge.Landing : double.NegativeInfinity;
        if (_movement.Speed > .05) _posture.StopDancing();
        // A request on the ground probes the slope behind the player. The ledge jump keeps the travel of its last
        // grounded step: the probe would now sample the floor below the edge.
        PlayerJumpApproach approach = !_posture.JumpPending ? default
            : _posture.Airborne ? _movement.LedgeJumpApproach()
            : _movement.JumpApproach(x, z, support, _posture.HasElevatedFeet, _ground.Surface, _ground.Volumes, hasTunnels);
        var poweredFlight = _posture.PoweredFlight;
        var wasAirborne = _posture.Airborne;
        _posture.Advance(PostureFrame, support, ceiling, delta, phase, weight, landing, approach);
        if (wasAirborne && !_posture.Airborne) PlayerFeet.TouchDown(poweredFlight);
        _movement.SetAirborne(_posture.Airborne);
        _movement.SpeedScale = _posture.SpeedScale;
        return PostureFrame;
    }

    [JSExport]
    internal static void ClearPlayerInput(bool keepPad)
    {
        Input.Clear(keepPad);
        _posture.CancelJumpInput();
    }

    internal static bool ApplyPlayerInputKey(string code, bool down, bool canJump = false)
        => HandlePostureKey(code, down, canJump) || Input.SetKey(code, down);

    private static bool HandlePostureKey(string code, bool down, bool canJump = false)
    {
        if (code is not ("Space" or "KeyC" or "KeyX" or "KeyZ" or "KeyF" or "KeyG" or "KeyH")) return false;
        if (!(_movement.NaturalGait || (canJump && code == "Space")) || (!down && code != "Space")) return true;
        if ((Carry.Active || DragActive) && code is "KeyX" or "KeyZ" or "KeyF" or "KeyG" or "KeyH") return true;
        if (DragActive && code == "Space" && down && _posture.Target != PlayerPosture.Kind.Fallen) return true;
        if (code == "KeyH")
        {
            _posture.StopDancing();
            AuthoredLayers.Gestures.Next();
            return true;
        }
        if (code == "Space")
        {
            var fallen = _posture.Target == PlayerPosture.Kind.Fallen;
            _posture.SetJumpInput(down);
            if (fallen && _posture.Target == PlayerPosture.Kind.Standing)
            {
                Balance.ResetDynamics();
                LimbPendulums.Reset();
            }
        }
        else _posture.Toggle(code switch
        {
            "KeyC" => PlayerPosture.Kind.Crouching,
            "KeyX" => PlayerPosture.Kind.Crawling,
            "KeyZ" => PlayerPosture.Kind.Lying,
            "KeyG" => PlayerPosture.Kind.Dancing,
            _ => PlayerPosture.Kind.Sitting
        });
        _movement.SpeedScale = _posture.SpeedScale;
        return true;
    }
}
