using System.Numerics;
using System.Runtime.InteropServices;

namespace Ultima.Terrain;

internal sealed partial class PlayerCharacterSpace
{
    private sealed class Body
    {
        internal Vector3 Position;
        internal int Revision;
        internal readonly List<PlayerCharacterBox> Boxes = [];
    }
}
