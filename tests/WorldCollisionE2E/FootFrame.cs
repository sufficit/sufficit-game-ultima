internal sealed record FootFrame(double X, double Z, Position Direction, double Bend, double Lateral, double SoleHeight, double Floor)
{
    public double Pitch => Math.Asin(Math.Clamp(-Direction.Y, -1, 1));
    public bool Planted => Math.Abs(Pitch) < 1e-6 && SoleHeight - Floor < .012;
    // The toe has left the ground. During heel-off the ankle rises and pitches while the toe stays
    // planted; the reach covers the tallest avatar's foot (ankle to ball, metres).
    public bool Swinging => SoleHeight - Floor > .22 * Math.Sin(Math.Max(0, Pitch)) + .012;
    public double Swivel => Bend > .025 ? Lateral / Bend : 0;
    public double ToeSide(double yaw) => Direction.X * Math.Cos(yaw) - Direction.Z * Math.Sin(yaw);
    public double Distance(FootFrame other) => double.Hypot(X - other.X, Z - other.Z);
}
