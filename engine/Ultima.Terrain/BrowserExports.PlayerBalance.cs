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

    private static void AdvancePlayerBalance(Span<double> pose, Span<double> gait, double speed, double delta)
    {
        gait[2] += _player.Ledge.Lean * _player.Body.LegSpacing;
        var center = PlayerSegmentMass.Center(_player.Body, pose, gait, PostureFrame[2]);

        // The lateral channels are deviations from the hips' stance width.
        var (leftX, leftZ) = PlayerLimbRetraction.SoleCentre(0, 0, 0, -1, _player.Body.LegSpacing, pose[41], pose[28], _player.Body.ShoeOffset, pose[39]);
        var (rightX, rightZ) = PlayerLimbRetraction.SoleCentre(0, 0, 0, 1, _player.Body.LegSpacing, pose[42], pose[33], _player.Body.ShoeOffset, pose[40]);
        var left = new Vector2((float)leftX, (float)leftZ);
        var right = new Vector2((float)rightX, (float)rightZ);
        var leftPlanted = _player.Ledge.SupportingSide <= 0 && pose[29] < .012 && pose[27] >= pose[24] - _player.Body.KneeHeight;
        var rightPlanted = _player.Ledge.SupportingSide >= 0 && pose[34] < .012 && pose[32] >= pose[24] - _player.Body.KneeHeight;
        if (!leftPlanted) left = right;
        if (!rightPlanted) right = left;
        var sole = new Vector2((float)(_player.Body.LegRadius * 1.25), (float)(_player.Body.Height * .085));

        var impact = _player.Movement.TakeBalanceImpact();
        if (impact != 0)
            _player.Balance.Impulse(new(0, (float)(_player.Body.Mass * impact)), _player.Body.Mass, center.Y);
        var previous = _player.Balance.Status;
        var status = _player.Balance.Advance(center, left, right, sole, speed, delta,
            !_player.Posture.Airborne && (leftPlanted || rightPlanted), true);
        if (status == PlayerBalance.State.Fallen)
        {
            _player.Posture.Fall(_player.Balance.FallYaw);
            _player.Movement.SpeedScale = 0;
            _player.Movement.Stop();
            return;
        }
        if (status == PlayerBalance.State.Stumbling && previous != status)
            _player.Movement.BrakeForBalance();

        var lean = _player.Balance.Lean;
        // Keep the foot IK targets fixed while the torso and head absorb the correction.
        pose[2] += Math.Clamp(lean.Y * .65, -.32, .32);
        pose[3] -= Math.Clamp(lean.X * .65, -.32, .32) + _player.Movement.TurnLean;
        pose[4] -= Math.Clamp(lean.Y * .48, -.23, .23);
        pose[5] += Math.Clamp(lean.X * .48, -.23, .23) + _player.Movement.TurnLean * .7;
        if (status == PlayerBalance.State.Stumbling)
        {
            var brace = Math.Min(.5, lean.Length() + .1);
            pose[10] -= brace;
            pose[11] -= brace;
        }
    }
}
