using System.Numerics;
using Ultima.Terrain;

// Supine fit, moved from the browser into C#.
internal static class PlayerRestFitChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var from = Vector3.Normalize(new(.2f, 1, .1f));
        var to = Vector3.Normalize(new(-.3f, .1f, -1));
        var opposite = PlayerRestFit.FromUnitVectors(Vector3.UnitY, -Vector3.UnitY);
        check("The shortest rotation maps one direction onto another, also when they are opposite",
            Vector3.Distance(Vector3.Transform(from, PlayerRestFit.FromUnitVectors(from, to)), to) < 1e-5 &&
            Vector3.Distance(Vector3.Transform(Vector3.UnitY, opposite), -Vector3.UnitY) < 1e-5);

        // A standing skeleton: the spine points up, the arms and legs hang down.
        var positions = new Dictionary<string, Vector3>
        {
            ["pelvis"] = new(0, .9f, 0), ["spine_01"] = new(0, 1, 0), ["spine_02"] = new(0, 1.1f, 0),
            ["spine_03"] = new(0, 1.25f, 0), ["neck_01"] = new(0, 1.45f, 0), ["head"] = new(0, 1.55f, 0),
            ["thigh_l"] = new(-.1f, .9f, 0), ["calf_l"] = new(-.1f, .5f, 0), ["foot_l"] = new(-.1f, .1f, 0), ["ball_l"] = new(-.1f, 0, .12f),
            ["thigh_r"] = new(.1f, .9f, 0), ["calf_r"] = new(.1f, .5f, 0), ["foot_r"] = new(.1f, .1f, 0), ["ball_r"] = new(.1f, 0, .12f),
        };
        foreach (var (side, x) in new[] { ("l", -1f), ("r", 1f) })
        {
            positions["upperarm_" + side] = new(.2f * x, 1.4f, 0);
            positions["lowerarm_" + side] = new(.22f * x, 1.12f, 0);
            positions["hand_" + side] = new(.23f * x, .87f, 0);
            positions["middle_01_" + side] = new(.23f * x, .79f, 0);
            positions["index_01_" + side] = new(.23f * x, .79f, .03f);
            positions["pinky_01_" + side] = new(.23f * x, .79f, -.03f);
        }
        var input = new double[PlayerRestFit.InputLength];
        for (var i = 0; i < PlayerRestFit.Joints.Length; i++)
        {
            var p = positions[PlayerRestFit.Joints[i]];
            (input[i * 3], input[i * 3 + 1], input[i * 3 + 2]) = (p.X, p.Y, p.Z);
        }
        var extras = PlayerRestFit.Joints.Length * 3;
        (input[extras], input[extras + 1], input[extras + 5], input[extras + 6], input[extras + 7]) = (0, 1, 0, .03, 1);
        var output = new double[PlayerRestFit.OutputLength];
        PlayerRestFit.Solve(input, output);
        var spine = new Quaternion((float)output[0], (float)output[1], (float)output[2], (float)output[3]);
        var turned = Vector3.Transform(Vector3.UnitY, spine);
        var target = Vector3.Normalize(new(0, .12f, -1));
        check("The first spine segment turns to its supine direction and the pelvis rests on the support",
            Vector3.Distance(turned, target) < 1e-4 && Math.Abs(output[^2] - (.03 + .082 - .9)) < 1e-6 &&
            Math.Abs(output[^3]) < 1e-9 && Math.Abs(output[^1]) < 1e-9);
    }
}
