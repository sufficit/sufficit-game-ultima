namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    // Projects the rendered ankles onto the player's local lateral axis.
    internal (double Left, double Right) AnkleOffsets(double yaw)
    {
        var origin = Root.WorldMatrix.Translation;
        var sine = Math.Sin(yaw);
        var cosine = Math.Cos(yaw);
        double Lateral(int index)
        {
            var offset = _ankles[index].WorldMatrix.Translation - origin;
            return offset.X * cosine + offset.Z * sine;
        }

        return (Lateral(0), Lateral(1));
    }
}
