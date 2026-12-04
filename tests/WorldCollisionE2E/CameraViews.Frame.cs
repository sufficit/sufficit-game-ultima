internal static partial class CameraViews
{
    private sealed record CameraFrame(bool Visible, double X, double Y, double Z, double Heading,
        double EyeX, double EyeY, double EyeZ, double Yaw, double Vertical, double? Left, double? Right);
}
