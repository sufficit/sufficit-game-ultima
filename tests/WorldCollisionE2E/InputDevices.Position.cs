using Microsoft.Playwright;
using static BrowserTest;

internal static partial class InputDevices
{
    private sealed record Position(double X, double Z, double Y = 0)
    {
        internal double Distance(Position other) => double.Hypot(X - other.X, Z - other.Z);
    }
}
