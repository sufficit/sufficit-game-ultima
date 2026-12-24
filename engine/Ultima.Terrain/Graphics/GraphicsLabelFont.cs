using System.Globalization;
using System.Text;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// A 5 by 7 pixel font for name labels drawn without a browser canvas: letters, digits and a few marks; accents are
/// dropped and anything else shows as a question mark. Each glyph is 35 bits, row by row from the top, bit 0 leftmost.
/// </summary>
internal static class GraphicsLabelFont
{
    internal const int GlyphWidth = 5, GlyphHeight = 7;
    private const string Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789abcdefghijklmnopqrstuvwxyz-_.?'%";

    private static readonly ulong[] Glyphs =
    [
        0x4631FC62E, 0x3E317C62F, 0x3A210862E, 0x3E318C62F, 0x7C217843F, 0x04217843F,
        0x3A31E862E, 0x4631FC631, 0x38842108E, 0x19284211C, 0x452519531, 0x7C2108421,
        0x4631AD771, 0x4631CD671, 0x3A318C62E, 0x04217C62F, 0x59358C62E, 0x45257C62F,
        0x3E107043E, 0x10842109F, 0x3A318C631, 0x11518C631, 0x4775AC631, 0x462A22A31,
        0x108422A31, 0x7C222221F, 0x3A33AE62E, 0x3884210C4, 0x7C444422E, 0x3A304111F,
        0x211F4A988, 0x3A3083C3F, 0x3A317844C, 0x08422221F, 0x3A317462E, 0x1910F462E,
        0x7A3E83800, 0x3E319B421, 0x3A210B800, 0x7A31CDA10, 0x383F8B800, 0x084238A4C,
        0x3A1E8C7C0, 0x46319B421, 0x388421804, 0x192843008, 0x24A32A421, 0x388421086,
        0x4635AAC00, 0x46319B400, 0x3A318B800, 0x042F8C5E0, 0x421E8E6C0, 0x04219B400,
        0x3E0E0B800, 0x324211C42, 0x5B318C400, 0x11518C400, 0x2AB58C400, 0x454454400,
        0x3A1E8C620, 0x7C4447C00, 0x0000F8000, 0x7C0000000, 0x18C000000, 0x10044422E,
        0x000000084, 0x632222263,
    ];

    /// <summary>Whether the glyph of <paramref name="character"/> has ink at (x, y); a space has none.</summary>
    internal static bool Ink(char character, int x, int y)
    {
        if (character == ' ') return false;
        var index = Characters.IndexOf(character);
        if (index < 0) index = Characters.IndexOf('?');
        return (Glyphs[index] >> (y * GlyphWidth + x) & 1) != 0;
    }

    /// <summary>The text as this font can draw it: without accents and trimmed to <paramref name="limit"/> characters.</summary>
    internal static string Plain(string text, int limit)
    {
        var plain = new StringBuilder();
        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark && plain.Length < limit) plain.Append(character);
        }
        return plain.ToString();
    }
}
