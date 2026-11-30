using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // [x, z] of a remote avatar before its first pose, see WorldRemoteSpawn.Slot.
    [JSExport]
    internal static double[] RemoteSpawnSlot(int serial)
    {
        var (x, z) = WorldRemoteSpawn.Slot(serial);
        return [x, z];
    }

    // [x, z] world centre of a map cell, see TerrainMapGrid.
    [JSExport]
    internal static double[] MapCellCenter(double cx, double cz)
    {
        var (x, z) = TerrainMapGrid.CellCenter((long)cx, (long)cz);
        return [x, z];
    }
}
