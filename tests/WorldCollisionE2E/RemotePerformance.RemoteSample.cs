using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class RemotePerformance
{
    private sealed record RemoteSample(double[][] Rows, int RemoteShadowCasters, int EnabledAvatars);
}
