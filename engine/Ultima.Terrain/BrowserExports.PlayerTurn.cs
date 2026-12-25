using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>Turns a character's yaw toward <paramref name="target"/> along the shorter arc.</summary>
    [JSExport]
    internal static double TurnCharacterYaw(double current, double target, double delta, double rate)
        => PlayerTurn.Toward(current, target, delta, rate);
}
