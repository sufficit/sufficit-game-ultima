using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static double[] GardenPalmAnchors(double[] vertices, int[] indices, double[] query) =>
        _player.BindPalms(vertices, indices, query);

    [JSExport]
    internal static double GardenPalmBrace(double[] arms, double x, double y, double z, double yaw) =>
        WorldPalmContact.Brace(arms, new((float)x, (float)y, (float)z), (float)yaw);

    [JSExport]
    internal static double[] SolveGardenPalms(double[] arms) => _player.SolvePalms(arms);

    [JSExport]
    internal static double[] MeasureGardenPalms(double[] errors) =>
        [WorldPalmContact.ErrorCm(errors[0], errors[1], errors[2]), WorldPalmContact.ErrorCm(errors[3], errors[4], errors[5])];
}
