internal sealed record GaitFrame(double X, double Z, double G, double Yaw, double TorsoYaw, FootFrame[] Feet,
    double Bend, double Roll, double ArmBrace)
{
    public double Distance(GaitFrame other) => double.Hypot(X - other.X, Z - other.Z);
}
