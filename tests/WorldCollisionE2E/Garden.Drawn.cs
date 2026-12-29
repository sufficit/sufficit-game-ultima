internal static partial class Garden
{
    private sealed record Drawn(bool Visible, double[] Scale, double Yaw, double? Height, double[][] Colors, DrawnLight? Light);
}
