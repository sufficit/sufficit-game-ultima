using Ultima.Terrain;

internal static class TerrainGroundComposerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A 2 by 2 palette: grey colour, the grass mask fully on in the left column, the dirt mask off.
        const int samples = 2, plane = samples * samples * 4;
        var planes = new byte[plane * 3];
        for (var i = 0; i < samples * samples; i++)
        {
            planes[i * 4] = planes[i * 4 + 1] = planes[i * 4 + 2] = 100;
            planes[i * 4 + 3] = 255;
            planes[plane + i * 4 + 3] = (byte)(i % samples == 0 ? 255 : 0);
        }
        // Tiles of 2 by 2: grass is pure green, dirt pure red.
        var tiles = new byte[2 * 16];
        for (var i = 0; i < 4; i++)
        {
            tiles[i * 4 + 1] = 200; tiles[i * 4 + 3] = 255;
            tiles[16 + i * 4] = 200; tiles[16 + i * 4 + 3] = 255;
        }
        var image = TerrainGroundComposer.Compose(planes, samples, tiles, 2, 2, 4);
        int Pixel(int x, int y, int c) => image[(y * 4 + x) * 4 + c];
        check("The composed ground keeps the palette where masks are off and the tile where a mask is full",
            Pixel(0, 0, 0) == 0 && Pixel(0, 0, 1) == 200 && Pixel(3, 0, 0) == 100 && Pixel(3, 0, 1) == 100 && Pixel(3, 0, 3) == 255);
        check("Mask edges blend bilinearly as a canvas scales the palette",
            Pixel(1, 0, 1) is > 100 and < 200 && Pixel(2, 0, 1) is > 100 and < 200 && Pixel(1, 0, 1) > Pixel(2, 0, 1));

        var lawn = new byte[48];
        tiles.CopyTo(lawn, 0);
        for (var i = 0; i < 4; i++)
        {
            lawn[32 + i * 4] = (byte)(20 + 160 * (i % 2));
            lawn[32 + i * 4 + 1] = 60;
            lawn[32 + i * 4 + 3] = 255;
        }
        var covered = TerrainGroundComposer.Compose(planes, samples, lawn, 2, 2, 4, (-.42, 0), .14);
        var nextPeriod = TerrainGroundComposer.Compose(planes, samples, lawn, 2, 2, 4, (.98, 0), .14);
        check("The lawn surface follows grass coverage and repeats in world metres",
            covered.SequenceEqual(nextPeriod) && covered[0] > 0 && covered[1] < 100 &&
            covered[12] == 100 && covered[13] == 100);
    }
}
