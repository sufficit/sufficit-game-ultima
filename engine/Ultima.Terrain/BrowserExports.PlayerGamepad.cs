using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>Applies the gamepad button mask and returns <see cref="PlayerGamepadButtons.Events"/> flags.</summary>
    [JSExport]
    internal static int SetPlayerInputButtons(int mask) => ApplyPlayerInputButtons(mask);

    internal static int ApplyPlayerInputButtons(int mask, bool canJump = false)
        => (int)_player.PadButtons.Update(mask, (code, down) => ApplyPlayerInputKey(code, down, canJump));
}
