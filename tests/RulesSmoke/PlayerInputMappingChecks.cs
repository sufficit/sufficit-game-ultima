using Ultima.Terrain;

// Gamepad button mapping and body turning, both moved from the browser into C#.
internal static class PlayerInputMappingChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var buttons = new PlayerGamepadButtons();
        var keys = new List<string>();
        bool Key(string code, bool down)
        {
            keys.Add((down ? "+" : "-") + code);
            return true;
        }
        var interact = buttons.Update(1 << 0, Key);
        var held = buttons.Update(1 << 0, Key);
        var jump = buttons.Update(1 << 2, Key);
        var release = buttons.Update(0, Key);
        var close = buttons.Update(1 << 9, Key);
        buttons.Update(0, Key);
        var dance = buttons.Update((1 << 3) | (1 << 11), Key);
        check("Gamepad buttons fire on press, not while held",
            interact == (PlayerGamepadButtons.Events.Interact | PlayerGamepadButtons.Events.Pressed) &&
            held == PlayerGamepadButtons.Events.None &&
            close == (PlayerGamepadButtons.Events.Close | PlayerGamepadButtons.Events.Pressed) &&
            dance.HasFlag(PlayerGamepadButtons.Events.CycleCamera));
        check("X, Y and LB hold the jump, dance and gesture keys",
            jump.HasFlag(PlayerGamepadButtons.Events.KeysChanged) && release.HasFlag(PlayerGamepadButtons.Events.KeysChanged) &&
            keys.SequenceEqual(["+Space", "-Space", "+KeyG"]));

        var turned = PlayerTurn.Toward(Math.PI - .1, -Math.PI + .1, 1, 50);
        check("Turning takes the shorter arc across the half turn",
            Math.Abs(Math.IEEERemainder(turned - (-Math.PI + .1), Math.Tau)) < 1e-9 &&
            Math.Abs(PlayerTurn.Toward(0, 1, 0, 16)) < 1e-12 &&
            Math.Abs(PlayerTurn.Toward(0, 1, 1d / 60, 16) - (1 - Math.Exp(-16d / 60))) < 1e-12);
        var mildTurn = PlayerTurn.TravelLean(0, 1.75, .04, 1.75, 1d / 60);
        check("Ground travel leans into the curve and caps sharp bends",
            mildTurn is > 0 and < .085 && PlayerTurn.TravelLean(0, 4, 4, 0, 1d / 60) == .085 &&
            PlayerTurn.TravelLean(0, 4, -4, 0, 1d / 60) == -.085 &&
            PlayerTurn.TravelLean(0, 0, 4, 0, 1d / 60) == 0);
    }
}
