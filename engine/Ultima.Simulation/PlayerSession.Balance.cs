using System.Numerics;

namespace Ultima.Terrain;

// How one player keeps its balance over the planted feet.
internal sealed partial class PlayerSession
{
    // Newton-seconds one event may push the player with.
    private const float MaxBalanceImpulse = 350;

    /// <summary>Selects the balance profile an event names; an unknown name changes nothing and answers false.</summary>
    internal bool SetBalanceProfile(string? profile)
    {
        PlayerBalance.Profile? mode = profile switch
        {
            "normal" => PlayerBalance.Profile.Normal,
            "drunk" => PlayerBalance.Profile.Drunk,
            "focused" => PlayerBalance.Profile.Focused,
            _ => null
        };
        if (mode is not { } known) return false;
        Balance.Mode = known;
        return true;
    }

    /// <summary>Pushes a player who stands or crouches, in newton-seconds; answers whether the push was applied.</summary>
    internal bool PushBalance(double lateral, double forward)
    {
        if (!Movement.NaturalGait || !double.IsFinite(lateral) || !double.IsFinite(forward) ||
            Posture.Target is not (PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching)) return false;
        var impulse = new Vector2((float)Math.Clamp(lateral, -MaxBalanceImpulse, MaxBalanceImpulse),
            (float)Math.Clamp(forward, -MaxBalanceImpulse, MaxBalanceImpulse));
        var magnitude = impulse.Length();
        if (magnitude > MaxBalanceImpulse) impulse *= MaxBalanceImpulse / magnitude;
        Balance.Impulse(impulse, Body.Mass, Math.Max(.32, Balance.Center.Y > 0 ? Balance.Center.Y : Body.HipHeight));
        return true;
    }

    private void AdvanceBalance(Span<double> pose, Span<double> gait, double speed, double delta)
    {
        gait[2] += Ledge.Lean * Body.LegSpacing;
        var center = PlayerSegmentMass.Center(Body, pose, gait, _postureFrame[2]);

        // The lateral channels are deviations from the hips' stance width.
        var (leftX, leftZ) = PlayerLimbRetraction.SoleCentre(0, 0, 0, -1, Body.LegSpacing, pose[41], pose[28], Body.ShoeOffset, pose[39]);
        var (rightX, rightZ) = PlayerLimbRetraction.SoleCentre(0, 0, 0, 1, Body.LegSpacing, pose[42], pose[33], Body.ShoeOffset, pose[40]);
        var left = new Vector2((float)leftX, (float)leftZ);
        var right = new Vector2((float)rightX, (float)rightZ);
        var leftPlanted = Ledge.SupportingSide <= 0 && pose[29] < .012 && pose[27] >= pose[24] - Body.KneeHeight;
        var rightPlanted = Ledge.SupportingSide >= 0 && pose[34] < .012 && pose[32] >= pose[24] - Body.KneeHeight;
        if (!leftPlanted) left = right;
        if (!rightPlanted) right = left;
        var sole = new Vector2((float)(Body.LegRadius * 1.25), (float)(Body.Height * .085));

        var impact = Movement.TakeBalanceImpact();
        if (impact != 0)
            Balance.Impulse(new(0, (float)(Body.Mass * impact)), Body.Mass, center.Y);
        var previous = Balance.Status;
        var status = Balance.Advance(center, left, right, sole, speed, delta,
            !Posture.Airborne && (leftPlanted || rightPlanted), true);
        if (status == PlayerBalance.State.Fallen)
        {
            Posture.Fall(Balance.FallYaw);
            Movement.SpeedScale = 0;
            Movement.Stop();
            return;
        }
        if (status == PlayerBalance.State.Stumbling && previous != status)
            Movement.BrakeForBalance();

        var lean = Balance.Lean;
        // Keep the foot IK targets fixed while the torso and head absorb the correction.
        pose[2] += Math.Clamp(lean.Y * .65, -.32, .32);
        pose[3] -= Math.Clamp(lean.X * .65, -.32, .32) + Movement.TurnLean;
        pose[4] -= Math.Clamp(lean.Y * .48, -.23, .23);
        pose[5] += Math.Clamp(lean.X * .48, -.23, .23) + Movement.TurnLean * .7;
        if (status == PlayerBalance.State.Stumbling)
        {
            var brace = Math.Min(.5, lean.Length() + .1);
            pose[10] -= brace;
            pose[11] -= brace;
        }
    }
}
