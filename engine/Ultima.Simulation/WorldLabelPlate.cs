namespace Ultima.Terrain;

/// <summary>
/// The picture of a label: white ink on a dark translucent plate, with an optional state dot before the text.
/// RGBA, row by row from the top. It uses no renderer type.
/// </summary>
internal sealed record WorldLabelPlate(int Width, int Height, byte[] Pixels)
{
    private const int Scale = 4, Padding = 3, Cell = WorldLabelFont.GlyphWidth + 1;

    /// <summary>Paints <paramref name="text"/>; <paramref name="tone"/> (0xRRGGBB) adds the state dot.</summary>
    internal static WorldLabelPlate Paint(string text, uint? tone = null)
    {
        var dotWidth = tone is null ? 0 : Cell;
        int width = (text.Length * Cell - 1 + Padding * 2 + dotWidth) * Scale, height = (WorldLabelFont.GlyphHeight + Padding * 2) * Scale;
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                int column = x / Scale - Padding - dotWidth, row = y / Scale - Padding;
                var (red, green, blue, alpha) = Inked(text, column, row) ? (255, 255, 255, 255) : (12, 18, 16, 150);
                if (tone is uint rgb && (column + 4) * (column + 4) + (row - 3) * (row - 3) <= 4)
                    (red, green, blue, alpha) = ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                var i = (y * width + x) * 4;
                (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ((byte)red, (byte)green, (byte)blue, (byte)alpha);
            }
        }
        return new(width, height, pixels);
    }

    private static bool Inked(string text, int column, int row) =>
        column >= 0 && row is >= 0 and < WorldLabelFont.GlyphHeight && column % Cell < WorldLabelFont.GlyphWidth &&
        column / Cell < text.Length && WorldLabelFont.Ink(text[column / Cell], column % Cell, row);
}
