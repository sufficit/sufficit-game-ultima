namespace Ultima.Terrain;

/// <summary>
/// How far the camera may sit from a target along an offset of the given length, in engine coordinates: the view
/// answers from the geometry it shows, never more than the length.
/// </summary>
internal delegate double PlayerCameraReach(double x, double y, double z, double offsetX, double offsetY, double offsetZ, double length);
