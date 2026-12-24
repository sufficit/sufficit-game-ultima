using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Player input goes through the engine's own state (PlayerInput, postures and gamepad buttons), as in the
    // Babylon.js game: the page delivers keys, touch sticks and gamepad readings and each frame reads one input frame
    // ([x, z, analog x, analog z, look x, look y, run]).
    private double[] _input = new double[7];

    /// <summary>Key state by <c>KeyboardEvent.code</c>; a frozen player ignores new presses.</summary>
    internal void Key(string code, bool down)
    {
        if (code == "KeyR")
        {
            if (down) ToggleCarry();
            return;
        }
        if (!_frozen || !down) BrowserExports.ApplyPlayerInputKey(code, down, PlayerCanJump);
    }

    /// <summary>
    /// One input the page delivers (the methods of the Babylon.js game's input bridge): stick [which, x, y],
    /// pad [x, y, look x, look y, dpad x, dpad y], padButtons [mask], clear and key [code, down]; JSON array of values.
    /// </summary>
    internal void Input(string method, string argsJson)
    {
        using var document = JsonDocument.Parse(argsJson.Length == 0 ? "[]" : argsJson);
        var args = document.RootElement;
        double Value(int index) => args.GetArrayLength() > index && args[index].ValueKind == JsonValueKind.Number ? args[index].GetDouble() : 0;
        switch (method)
        {
            case "key":
                if (args.GetArrayLength() > 1 && args[0].GetString() is { } code) Key(code, args[1].ValueKind == JsonValueKind.True);
                break;
            case "stick":
                var look = args.GetArrayLength() > 0 && args[0].GetString() == "look";
                if (!_frozen || (Value(1) == 0 && Value(2) == 0)) BrowserExports.SetPlayerInputTouch(look, Value(1), Value(2));
                break;
            case "pad":
                // Flag 2: the gamepad is the device in use (the page shows its hints).
                if ((BrowserExports.SetPlayerInputPad(Value(0), Value(1), Value(2), Value(3), Value(4), Value(5)) & 2) != 0)
                    _events.Enqueue("{\"inputMode\":\"gamepad\"}");
                break;
            case "padButtons":
                // Flags from PlayerGamepadButtons.Events: 1 interact, 2 close, 4 camera, 8 pressed, 32 carry.
                var events = BrowserExports.ApplyPlayerInputButtons((int)Value(0), PlayerCanJump && !_frozen);
                if ((events & 8) != 0) _events.Enqueue("{\"inputMode\":\"gamepad\"}");
                if ((events & 1) != 0) _events.Enqueue("{\"interact\":true}");
                if ((events & 2) != 0) _events.Enqueue("{\"close\":true}");
                if ((events & 4) != 0) CycleView(capture: false);
                if ((events & 32) != 0) ToggleCarry();
                break;
            case "clear":
                BrowserExports.ClearPlayerInput(false);
                break;
        }
    }
}
