using System.Numerics;
using Ultima.Terrain;

// Articulated leg quaternions, moved from the browser rig into C#.
internal static class PlayerLegRotationChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var (hip, ankle) = PlayerLegRotations.Solve(0, 0, 0, 0, 0, 0, .41, .42);
        check("A straight leg keeps identity hip and ankle rotations",
            Angle(hip, Quaternion.Identity) < 1e-6 && Angle(ankle, Quaternion.Identity) < 1e-6);

        // The chain hip roll, hip, knee and ankle must leave the sole at its contact heading and
        // pitch, whatever the roll and swivel, so the foot stays planted.
        var planted = true;
        foreach (var (h, k, a, roll, yaw, swivel) in new[]
        {
            (.4, .7, -.2, .05, .3, 0d), (-.3, .2, .1, -.08, -.5, .25), (.9, 1.4, -.6, .1, .2, -.4)
        })
        {
            var (hipRotation, ankleRotation) = PlayerLegRotations.Solve(h, k, a, roll, yaw, swivel, .41, .43);
            var chain = Quaternion.CreateFromYawPitchRoll(0, 0, (float)roll) * hipRotation *
                Quaternion.CreateFromYawPitchRoll(0, (float)k, 0) * ankleRotation;
            planted &= Angle(chain, Quaternion.CreateFromYawPitchRoll((float)yaw, (float)(h + k + a), 0)) < 1e-4;
        }
        check("Hip roll and swivel leave the sole at its contact heading", planted);

        Span<double> input = stackalloc double[16];
        Span<double> output = stackalloc double[16];
        ReadOnlySpan<double> values = [.4, .7, -.2, .05, .3, .1, .41, .43];
        values.CopyTo(input);
        values.CopyTo(input[8..]);
        PlayerLegRotations.Write(input, output, 2);
        check("The batched solve writes both legs", output[..8].SequenceEqual(output[8..]) && output[3] != 0);
    }

    private static double Angle(Quaternion a, Quaternion b) => 2 * Math.Acos(Math.Min(1, Math.Abs(Quaternion.Dot(a, b))));
}
