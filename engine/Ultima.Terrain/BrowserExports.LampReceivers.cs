using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldLampReceivers LampReceivers = new();

    // See WorldLampReceivers.SetLamps: lamps [x, y, z, pole height, scale y] each; returns light positions [x, y, z].
    [JSExport]
    internal static double[] SetLampLayout(double[] lamps) => LampReceivers.SetLamps(lamps);

    // See WorldLampReceivers.Assign: meshes [min x, min z, max x, max z, is ground] each; returns [mesh, lamp] pairs.
    [JSExport]
    internal static int[] AssignLampReceivers(double[] meshes) => LampReceivers.Assign(meshes);
}
