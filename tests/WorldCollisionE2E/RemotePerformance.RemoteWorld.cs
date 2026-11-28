using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class RemotePerformance
{
    private sealed record RemoteWorld(ModelsState? Models, AssetQueue? Assets, MapState? Map);
}
