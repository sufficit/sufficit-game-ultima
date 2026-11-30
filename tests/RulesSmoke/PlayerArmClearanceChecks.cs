using System.Numerics;
using Ultima.Terrain;

internal static class PlayerArmClearanceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // Joints sampled from the dressed avatar before the clearance pass.
        double[] crouch = [
            -.0122, .998, -.0106, -.0266, 1.125, .0148,
            -.2203, 1.2308, .2264, -.1428, 1.1878, -.0102, .0063, 1.0079, .1107, .0505, .9602, .2027,
            0, 0, 0, 1, 0, 0, 0, 1,
            .1634, 1.2687, .2255, .0954, 1.2077, -.0101, -.0595, 1.0802, .1602, -.1416, 1.0552, .2332,
            0, 0, 0, 1, 0, 0, 0, 1
        ];
        var output = new double[PlayerArmClearance.OutputLength];
        PlayerArmClearance.Correct(crouch, output);
        var left = RebuildArm(crouch[6..], output);
        var right = RebuildArm(crouch[26..], output[8..]);
        check("Crouched elbows leave the torso while preserving the bone lengths",
            left.Elbow.X < -.20f && right.Elbow.X > .16f &&
            Math.Abs(Vector3.Distance(Position(crouch[6..]), left.Elbow) - Vector3.Distance(Position(crouch[6..]), Position(crouch[9..]))) < .0001f &&
            Math.Abs(Vector3.Distance(right.Elbow, right.Wrist) - Vector3.Distance(Position(crouch[29..]), Position(crouch[32..]))) < .0001f);
        check("The corrected crouch keeps its hands separated", Vector3.Distance(left.Wrist, right.Wrist) > .075f);

        double[] free = [
            0, 1.02, -.03, 0, 1.15, -.03,
            -.2, 1.38, .02, -.26, 1.14, .02, -.28, .89, .05, -.28, .80, .07,
            0, 0, 0, 1, 0, 0, 0, 1,
            .2, 1.38, .02, .26, 1.14, .02, .28, .89, .05, .28, .80, .07,
            0, 0, 0, 1, 0, 0, 0, 1
        ];
        PlayerArmClearance.Correct(free, output);
        check("Clear hanging arms keep their original pose", output.All(value => value == 0));
    }

    private static (Vector3 Elbow, Vector3 Wrist) RebuildArm(ReadOnlySpan<double> data, ReadOnlySpan<double> pose)
    {
        var shoulder = Position(data);
        var elbow = Position(data[3..]);
        var wrist = Position(data[6..]);
        var correctedElbow = shoulder + Vector3.Transform(elbow - shoulder, Rotation(pose));
        return (correctedElbow, correctedElbow + Vector3.Transform(wrist - elbow, Rotation(pose[4..])));
    }

    private static Vector3 Position(ReadOnlySpan<double> value) => new((float)value[0], (float)value[1], (float)value[2]);

    private static Quaternion Rotation(ReadOnlySpan<double> value) =>
        new((float)value[0], (float)value[1], (float)value[2], (float)value[3]);
}
