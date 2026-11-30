internal static partial class PlayerPoses
{
    private sealed record Pose(double HeadY, double HeadZ, double HeadWorldY, double[] LeftHand, double[] RightHand, double[] FootY);
}
