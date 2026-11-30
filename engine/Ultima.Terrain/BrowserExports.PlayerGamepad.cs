using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly PlayerGamepadButtons PadButtons = new();

    /// <summary>Applies the gamepad button mask and returns <see cref="PlayerGamepadButtons.Events"/> flags.</summary>
    [JSExport]
    internal static int SetPlayerInputButtons(int mask) =>
        (int)PadButtons.Update(mask, (code, down) => HandlePostureKey(code, down) || Input.SetKey(code, down));
}
