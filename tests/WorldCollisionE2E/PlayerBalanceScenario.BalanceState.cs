using Microsoft.Playwright;
using static BrowserTest;

internal static partial class PlayerBalanceScenario
{
    private sealed record BalanceState(string Profile, string State, double Mass, double Weight, double Gravity, double Margin, Center Center);
}
