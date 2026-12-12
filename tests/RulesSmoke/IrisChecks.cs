internal static class IrisChecks
{
    internal static void Run(Action<string, bool> Check)
    {
        byte[] irisPixels = [150, 80, 20, 99, 100, 70, 50, 255, 255, 150, 30, 1, 20, 2, 1, 255, 220, 220, 220, 255];
        Ultima.Terrain.Graphics.GraphicsIris.Tint(irisPixels, new(.1, .5, 1));
        Check("Iris matches Babylon including partial saturation, clipping, alpha, pupil and white",
            irisPixels.AsSpan().SequenceEqual(new byte[] { 30, 151, 255, 99, 55, 103, 170, 255, 55, 255, 255, 1, 20, 2, 1, 255, 220, 220, 220, 255 }));
    }
}
