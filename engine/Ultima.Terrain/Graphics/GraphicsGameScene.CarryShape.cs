using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Local bounds of a prototype and its widest horizontal reach where the hands close.
    private sealed record CarryShape(Vector3 Min, Vector3 Max, double Reach);
}
