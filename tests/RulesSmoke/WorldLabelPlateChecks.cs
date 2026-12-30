using Ultima.Terrain;

// A label is painted with no scene, page or graphics card.
internal static class WorldLabelPlateChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var plain = WorldLabelPlate.Paint("A");
        check("a label plate fits its text and margins", plain.Width == 44 && plain.Height == 52 && plain.Pixels.Length == 44 * 52 * 4);
        check("a label plate is dark and translucent", At(plain, 0, 0) == (12, 18, 16, 150));
        check("the first row of an A is inked only in its middle",
            At(plain, 12, 12) == (12, 18, 16, 150) && At(plain, 16, 12) == (255, 255, 255, 255));
        var toned = WorldLabelPlate.Paint("A", 0xFFD27D);
        check("a state dot widens the plate by one letter", toned.Width == 68 && toned.Height == 52);
        check("a state dot has the colour of its state", At(toned, 20, 24) == (0xFF, 0xD2, 0x7D, 255));
        check("the text moves aside for the state dot", At(toned, 40, 12) == (255, 255, 255, 255));
        check("a letter the font lacks shows as a question mark",
            WorldLabelPlate.Paint("\u20AC").Pixels.AsSpan().SequenceEqual(WorldLabelPlate.Paint("?").Pixels));
        check("a label drops accents and stops at its limit", WorldLabelFont.Plain("Jos\u00E9 Maria", 6) == "Jose M");
        var long80 = new string('a', 80);
        check("names, tasks and signs each stop at their own length",
            WorldLabelText.Name(long80).Length == 24 && WorldLabelText.Task(long80).Length == 32 && WorldLabelText.Sign(long80).Length == 64);
        check("a player without a name gets no label", WorldLabelText.Name(null) == "" && WorldLabelText.Name("  ") == "");
        check("names and tasks lose outer spaces, a sign keeps them",
            WorldLabelText.Name(" Ana ") == "Ana" && WorldLabelText.Task(" Ana ") == "Ana" && WorldLabelText.Sign(" Ana ") == " Ana ");
    }

    private static (byte, byte, byte, byte) At(WorldLabelPlate plate, int x, int y)
    {
        var i = (y * plate.Width + x) * 4;
        return (plate.Pixels[i], plate.Pixels[i + 1], plate.Pixels[i + 2], plate.Pixels[i + 3]);
    }
}
