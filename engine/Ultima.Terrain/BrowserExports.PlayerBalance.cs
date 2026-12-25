using System.Numerics;
using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] BalanceSnapshot = new double[11];

    [JSExport]
    internal static bool SetPlayerBalanceProfile(string profile)
    {
        switch (profile)
        {
            case "normal": _player.Balance.Mode = PlayerBalance.Profile.Normal; return true;
            case "drunk": _player.Balance.Mode = PlayerBalance.Profile.Drunk; return true;
            case "focused": _player.Balance.Mode = PlayerBalance.Profile.Focused; return true;
            default: return false;
        }
    }

    [JSExport]
    internal static bool ApplyPlayerBalanceImpulse(double lateral, double forward)
    {
        if (!_player.Movement.NaturalGait || !double.IsFinite(lateral) || !double.IsFinite(forward) ||
            _player.Posture.Target is not (PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching)) return false;
        var impulse = new Vector2((float)Math.Clamp(lateral, -350, 350), (float)Math.Clamp(forward, -350, 350));
        var magnitude = impulse.Length();
        if (magnitude > 350) impulse *= 350 / magnitude;
        _player.Balance.Impulse(impulse, _player.Body.Mass, Math.Max(.32, _player.Balance.Center.Y > 0 ? _player.Balance.Center.Y : _player.Body.HipHeight));
        return true;
    }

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
