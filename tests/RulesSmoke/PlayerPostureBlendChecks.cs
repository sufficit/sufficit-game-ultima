using Ultima.Terrain;

internal static class PlayerPostureBlendChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const int c = PlayerPostureBlend.Channel;
        var pose = new double[c + 17];
        double[] current = [.1, .2, -.3, .4, .5, .25, -.35, .45, .55];
        var output = new double[PlayerPostureBlend.OutputSize];

        PlayerPostureBlend.Apply(pose, current, output);
        check("A neutral posture frame leaves the rig angles unchanged",
            output.AsSpan(0, PlayerPostureBlend.AngleCount).SequenceEqual(current) && output[9] == 0);

        pose[c] = .05;      // Upper-body pitch adds.
        pose[c + 1] = 1;    // Fully prone: shoulders and elbows take the prone targets.
        pose[c + 5] = 1.2;  // Left shoulder prone target.
        pose[c + 6] = -.8;  // Left elbow prone target.
        pose[c + 8] = .1;   // Left elbow extra bend subtracts.
        pose[c + 4] = .5;   // Legs at half weight.
        pose[c + 9] = .6;   // Left hip target added after the blend.
        pose[c + 10] = .2;  // Left knee target added after the blend.
        PlayerPostureBlend.Apply(pose, current, output);
        check("Prone, leg weight and offsets blend as the renderer did",
            Math.Abs(output[0] - .15) < 1e-12 && output[1] == 1.2 && Math.Abs(output[2] - (-.9)) < 1e-12 &&
            Math.Abs(output[3] - (.4 * .5 + .6)) < 1e-12 && Math.Abs(output[4] - (.5 * .5 + .2)) < 1e-12 && output[9] == 1);
    }
}
