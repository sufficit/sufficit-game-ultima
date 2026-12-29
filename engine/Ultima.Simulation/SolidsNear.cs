namespace Ultima.Terrain;

/// <summary>
/// Bounds of the solid objects touching a rectangle, without the held one: minimum and maximum x, z and height of each,
/// in engine space. The answer is only valid until the next call.
/// </summary>
internal delegate ReadOnlySpan<double> SolidsNear(double x, double z, double halfX, double halfZ);
