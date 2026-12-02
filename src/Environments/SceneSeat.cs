namespace Ultima.Environments;

/// <summary>Where a character of the scene stands, in world metres, and the way it faces (radians, 0 looks along +Z).</summary>
/// <param name="Slide">Signed metres from the walkable approach to the cushion along the facing direction. Zero means standing.</param>
public sealed record SceneSeat(double X, double Z, double Yaw, double Slide = 0);
