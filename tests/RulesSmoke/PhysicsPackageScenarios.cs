using System.Numerics;
using Ultima.Models.Core;
using Ultima.Terrain;

// Deterministic player physics scenarios. Their outputs were recorded from the in-game
// implementation before it moved to Sufficit.Graphics.Physics, so the checks prove that the
// package reproduces the same balance, center of mass, limb pendulum and ankle results.
internal static class PhysicsPackageScenarios
{
    private static readonly Vector2 Left = new(-.09f, .06f), Right = new(.09f, .06f), Sole = new(.08f, .14f);

    internal static double[] CenterOfMass()
    {
        var body = Humanoid.ResolveBody(null);
        Span<double> pose = stackalloc double[46];
        Span<double> gait = stackalloc double[18];
        var values = new List<double>();
        void Add(Vector3 v) { values.Add(v.X); values.Add(v.Y); values.Add(v.Z); }
        Add(PlayerSegmentMass.Center(body, pose, gait, 0));
        for (var i = 0; i < pose.Length; i++) pose[i] = Math.Sin(i * 1.7) * .4;
        for (var i = 0; i < gait.Length; i++) gait[i] = Math.Cos(i * 2.3) * .3;
        Add(PlayerSegmentMass.Center(body, pose, gait, .12));
        pose[10] = -.75;
        Add(PlayerSegmentMass.Center(body, pose, gait, .28));
        return [.. values];
    }

    internal static double[] Balance()
    {
        var values = new List<double>();
        void Run(PlayerBalance.Profile mode, double impulse, double mass, int fps, bool supported, double speed)
        {
            var balance = new PlayerBalance { Mode = mode };
            var center = new Vector3(.01f, .95f, .035f);
            balance.Impulse(new((float)impulse, (float)(impulse * .3)), mass, center.Y);
            var peak = 0d;
            var fellAt = -1;
            for (var frame = 0; frame < fps * 3; frame++)
            {
                var stride = (float)(Math.Sin(frame / (double)fps * 6) * .05 * speed);
                var state = balance.Advance(center, Left + new Vector2(0, stride), Right - new Vector2(0, stride), Sole,
                    speed, 1d / fps, supported, true);
                peak = Math.Max(peak, balance.Lean.Length());
                if (state == PlayerBalance.State.Fallen && fellAt < 0) fellAt = frame;
            }
            values.AddRange([balance.Lean.X, balance.Lean.Y, peak, (double)balance.Status, fellAt,
                balance.Capture.X, balance.Capture.Y, balance.Margin, balance.FallYaw]);
        }
        Run(PlayerBalance.Profile.Normal, 0, 70, 120, true, 0);
        Run(PlayerBalance.Profile.Focused, 0, 70, 120, true, 0);
        Run(PlayerBalance.Profile.Drunk, 0, 70, 120, true, 0);
        Run(PlayerBalance.Profile.Normal, 42, 70, 30, true, 0);
        Run(PlayerBalance.Profile.Normal, 42, 70, 144, true, 0);
        Run(PlayerBalance.Profile.Normal, 62, 45, 120, true, 1.4);
        Run(PlayerBalance.Profile.Drunk, 300, 70, 120, true, 0);
        Run(PlayerBalance.Profile.Drunk, 300, 70, 120, false, 0);
        Run(PlayerBalance.Profile.Focused, -180, 90, 60, true, 2.5);
        values.Add(PlayerBalance.SupportMargin(new(.02f, .09f), Left, Right, Sole));
        values.Add(PlayerBalance.SupportMargin(new(.3f, -.2f), Left, Left, Sole));
        return [.. values];
    }

    internal static double[] LimbPendulums()
    {
        var body = Humanoid.ResolveBody(null);
        var pendulums = new PlayerLimbPendulums();
        var pose = new double[46];
        var gait = new double[18];
        var values = new List<double>();
        for (var frame = 0; frame < 240; frame++)
        {
            Array.Clear(pose);
            Array.Clear(gait);
            var tilt = Math.Sin(frame * .07) * .25 + (frame > 120 ? .4 : 0);
            pendulums.Apply(body, pose, gait, tilt, frame % 7 == 0 ? 1d / 30 : 1d / 90);
            if (frame % 40 == 39) values.AddRange([pose[2], pose[4], pose[10], pose[11], gait[8], gait[9], gait[10], gait[11]]);
        }
        return [.. values];
    }

    internal static double[] AnkleSwing()
    {
        var ankle = new PlayerAnkleSwing();
        var values = new List<double>();
        for (var frame = 0; frame < 180; frame++)
        {
            var drive = Math.Sin(frame * .11) * .2;
            var velocity = Math.Cos(frame * .05) * 1.6;
            var lift = .02 + .03 * Math.Abs(Math.Sin(frame * .09));
            var angle = ankle.Advance(drive, velocity, lift, .16, frame % 5 == 0 ? 0 : 1d / 75);
            if (frame % 30 == 29) values.Add(angle);
        }
        return [.. values];
    }
}
