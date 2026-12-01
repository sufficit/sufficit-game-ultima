using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // See WorldCanopyBend.Advance; returns the advanced states in the same layout.
    [JSExport]
    internal static double[] AdvanceCanopyBend(double[] states, double now, double step, double eyeX, double eyeZ, double detailRange)
    {
        WorldCanopyBend.Advance(states, now, step, eyeX, eyeZ, detailRange);
        return states;
    }
}
