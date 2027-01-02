using System.Numerics;

namespace Ultima.Terrain;

internal sealed partial class WorldCastTaskLayer<T>
{
    private sealed class Line
    {
        internal WorldCastTask Task;
        internal Vector3? Desk;
        internal int Age = -1;
        internal T? Drawn;
    }
}
