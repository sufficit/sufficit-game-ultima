namespace Ultima.Terrain;

/// <summary>
/// Turns the standard-mapping gamepad button mask into game events. Bit n of the mask is
/// button n: A (0) interacts, B (1) or Start (9) closes a dialog, R3 (11) cycles the camera,
/// RB (5) carries or sets down an object, and X (2), Y (3) and LB (4) hold the Space, G and H keys (jump, dance and gesture).
/// The directional pad reaches the game through the stick axes instead.
/// </summary>
internal sealed class PlayerGamepadButtons
{
    [Flags]
    internal enum Events
    {
        None = 0,
        Interact = 1,
        Close = 2,
        CycleCamera = 4,
        // A button went down, so on-screen hints should show the gamepad.
        Pressed = 8,
        // A held key changed and the movement input must be read again.
        KeysChanged = 16,
        Carry = 32,
    }

    private const int A = 0, B = 1, X = 2, Y = 3, LeftBumper = 4, RightBumper = 5, Start = 9, RightStick = 11;
    private static readonly (int Button, string Code)[] KeyButtons = [(X, "Space"), (Y, "KeyG"), (LeftBumper, "KeyH")];
    private int _previous;

    /// <param name="mask">Pressed buttons. The host clears the bits it should ignore, such as
    /// all but the close buttons while a text field has focus.</param>
    /// <param name="key">Receives key changes as (code, down) and returns whether input changed.</param>
    internal Events Update(int mask, Func<string, bool, bool> key)
    {
        var pressed = mask & ~_previous;
        var released = ~mask & _previous;
        _previous = mask;
        var events = Events.None;
        if (Has(pressed, A)) events |= Events.Interact;
        if (Has(pressed, RightBumper)) events |= Events.Carry;
        if (Has(pressed, B) || Has(pressed, Start)) events |= Events.Close;
        if (Has(pressed, RightStick)) events |= Events.CycleCamera;
        if (pressed != 0) events |= Events.Pressed;
        foreach (var (button, code) in KeyButtons)
        {
            if (Has(pressed, button) && key(code, true)) events |= Events.KeysChanged;
            if (Has(released, button) && key(code, false)) events |= Events.KeysChanged;
        }
        return events;
    }

    private static bool Has(int mask, int button) => (mask & (1 << button)) != 0;
}
