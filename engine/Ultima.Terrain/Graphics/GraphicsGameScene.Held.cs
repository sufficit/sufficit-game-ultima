using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The object in the player's hands and how far the lift has gone.
    private sealed class Held(CarryItem item, double grip)
    {
        internal CarryItem Item { get; } = item;
        internal double Grip { get; } = grip;
        internal double[] Closure { get; } = new double[2];
        internal double[]? SettledPose { get; set; }
        internal bool Attached { get; set; }
        internal bool Uprooted { get; set; }
        internal bool WasMoved { get; set; }
        internal double Lift { get; set; }
        internal Vector3 From { get; set; }
        internal Quaternion FromRotation { get; set; }
        internal double FromYaw { get; set; }
    }
}
