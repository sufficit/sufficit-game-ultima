using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] BalanceSnapshot = new double[11];

    [JSExport]
    internal static bool SetPlayerBalanceProfile(string profile) => _player.SetBalanceProfile(profile);

    [JSExport]
    internal static bool ApplyPlayerBalanceImpulse(double lateral, double forward) => _player.PushBalance(lateral, forward);

    [JSExport]
    internal static double[] GetPlayerBalance()
    {
        BalanceSnapshot[0] = (double)_player.Balance.Mode;
        BalanceSnapshot[1] = (double)_player.Balance.Status;
        BalanceSnapshot[2] = _player.Body.Mass;
        BalanceSnapshot[3] = _player.Balance.Center.X;
        BalanceSnapshot[4] = _player.Balance.Center.Y;
        BalanceSnapshot[5] = _player.Balance.Center.Z;
        BalanceSnapshot[6] = _player.Balance.Capture.X;
        BalanceSnapshot[7] = _player.Balance.Capture.Y;
        BalanceSnapshot[8] = _player.Balance.Margin;
        BalanceSnapshot[9] = PlayerSegmentMass.Gravity;
        BalanceSnapshot[10] = _player.Posture.Airborne ? 1 : 0;
        return BalanceSnapshot;
    }
}
