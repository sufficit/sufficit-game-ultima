namespace Ultima.Terrain;

// The keys, touch sticks and gamepad of one player, and the postures they ask for.
internal sealed partial class PlayerSession
{
    // canJump lets the jump key through while the natural gait is off. Returns whether the input changed.
    internal bool SetKey(string code, bool down, bool canJump = false)
        => HandlePostureKey(code, down, canJump) || Input.SetKey(code, down);

    internal PlayerGamepadButtons.Events SetPadButtons(int mask, bool canJump = false)
        => PadButtons.Update(mask, (code, down) => SetKey(code, down, canJump));

    internal void ClearInput(bool keepPad)
    {
        Input.Clear(keepPad);
        Posture.CancelJumpInput();
    }

    private bool HandlePostureKey(string code, bool down, bool canJump)
    {
        if (code is not ("Space" or "KeyC" or "KeyX" or "KeyZ" or "KeyF" or "KeyG" or "KeyH")) return false;
        if (!(Movement.NaturalGait || (canJump && code == "Space")) || (!down && code != "Space")) return true;
        if ((Carry.Active || Drag.Active) && code is "KeyX" or "KeyZ" or "KeyF" or "KeyG" or "KeyH") return true;
        if (Drag.Active && code == "Space" && down && Posture.Target != PlayerPosture.Kind.Fallen) return true;
        if (code == "KeyH")
        {
            Posture.StopDancing();
            AuthoredLayers.Gestures.Next();
            return true;
        }
        if (code == "Space")
        {
            var fallen = Posture.Target == PlayerPosture.Kind.Fallen;
            Posture.SetJumpInput(down);
            if (fallen && Posture.Target == PlayerPosture.Kind.Standing)
            {
                Balance.ResetDynamics();
                LimbPendulums.Reset();
            }
        }
        else Posture.Toggle(code switch
        {
            "KeyC" => PlayerPosture.Kind.Crouching,
            "KeyX" => PlayerPosture.Kind.Crawling,
            "KeyZ" => PlayerPosture.Kind.Lying,
            "KeyG" => PlayerPosture.Kind.Dancing,
            _ => PlayerPosture.Kind.Sitting
        });
        Movement.SpeedScale = Posture.SpeedScale;
        return true;
    }
}
