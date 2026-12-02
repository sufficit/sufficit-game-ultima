namespace Ultima.Environments;

/// <summary>Where a character of the scene stands, in world metres, and the way it faces (radians, 0 looks along +Z).</summary>
public sealed record SceneSeat(double X, double Z, double Yaw);
