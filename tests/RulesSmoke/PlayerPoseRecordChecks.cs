using Ultima.Terrain;

internal static class PlayerPoseRecordChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A stored pose stays within 400 m and one full turn of yaw",
            PlayerPoseRecord.Valid(400, -400, 2 * Math.PI) && !PlayerPoseRecord.Valid(400.01, 0, 0) &&
            !PlayerPoseRecord.Valid(0, double.NaN, 0) && !PlayerPoseRecord.Valid(0, 0, 7));

        check("A room pose is restored only inside the walls inset by 25 cm",
            PlayerPoseRecord.Restorable(1, 1, 0, double.NaN, double.NaN, double.NaN, double.NaN) &&
            PlayerPoseRecord.Restorable(1, 1, 0, 0, 4, 0, 4) &&
            !PlayerPoseRecord.Restorable(.25, 1, 0, 0, 4, 0, 4) &&
            !PlayerPoseRecord.Restorable(1, 3.8, 0, 0, 4, 0, 4) &&
            !PlayerPoseRecord.Restorable(1, 1, double.NaN, 0, 4, 0, 4));

        Span<double> pose = stackalloc double[3];
        PlayerPoseRecord.Quantize(1.23456, -2.0004, 1.234567, pose);
        check("The stored pose keeps millimetres and 1e-4 radian like JavaScript Math.round",
            pose[0] == 1.235 && pose[1] == -2 && pose[2] == 1.2346);

        PlayerPoseRecord.Quantize(0, 0, 3 * Math.PI / 2, pose);
        check("A yaw beyond half a turn wraps into [-π, π]", Math.Abs(pose[2] + 1.5708) < 1e-12);

        PlayerPoseRecord.Quantize(500, 0, 0, pose);
        check("A pose outside the world is not stored", double.IsNaN(pose[0]) && double.IsNaN(pose[2]));
    }
}
