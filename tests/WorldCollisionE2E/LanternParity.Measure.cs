internal static partial class LanternParity
{
    // Mean frame luminance with the lantern lit and unlit; Delta is what the light adds.
    private sealed record Measure(double Lit, double Dark)
    {
        public double Delta => Lit - Dark;
    }
}
