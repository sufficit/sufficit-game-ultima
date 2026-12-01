internal static partial class PlayerPoses
{
    private sealed record Pose(double HeadY, double HeadZ, double HeadWorldY, double KneeY, double[] LeftHand,
        double[] RightHand, double[] FootY, double ArmGap, double[] KneeX, double[] FingerY, double[] AnkleY);
}
