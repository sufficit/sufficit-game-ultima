namespace Ultima.Terrain;

/// <summary>Where a character of the scene stands and faces. Slide is the way to the cushion; zero means standing.</summary>
internal readonly record struct WorldCastSeat(double X, double Z, double Yaw, double Slide = 0);
