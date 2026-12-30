namespace Ultima.Terrain;

/// <summary>
/// How a label turns to be read: about the vertical only, so its text stays upright whatever the height of the eye.
/// It uses no renderer type.
/// </summary>
internal static class WorldLabelTurn
{
    /// <summary>
    /// The turn about the up axis, in radians, that points a label's front (+Z) at the eye. Both places are given in
    /// the axes the view draws in.
    /// </summary>
    internal static float Yaw(float eyeX, float eyeZ, float x, float z) => MathF.Atan2(eyeX - x, eyeZ - z);
}
