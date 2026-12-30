using Ultima.Terrain;

// Which portraits a scene accepts is decided with no scene, page or graphics card.
internal static class WorldCastPortraitChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static string Url(byte[] bytes) => "data:image/jpeg;base64," + Convert.ToBase64String(bytes);
        // A JPEG with only an optional comment and the header that holds its size.
        static byte[] Jpeg(int width, int height, bool comment = false) =>
        [
            0xff, 0xd8, .. comment ? new byte[] { 0xff, 0xfe, 0, 4, 1, 2 } : [],
            0xff, 0xc0, 0, 8, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 0, 0xff, 0xd9,
        ];

        var portrait = Jpeg(512, 256);
        check("A portrait within the limit keeps its bytes", WorldCastPortrait.Read(Url(portrait)) is { } read && read.AsSpan().SequenceEqual(portrait));
        check("The size is found after other segments", WorldCastPortrait.Read(Url(Jpeg(64, 64, comment: true))) is not null);
        check("A portrait too wide or too tall is refused", WorldCastPortrait.Read(Url(Jpeg(513, 64))) is null && WorldCastPortrait.Read(Url(Jpeg(64, 513))) is null);
        check("A portrait without a size is refused", WorldCastPortrait.Read(Url(Jpeg(0, 64))) is null && WorldCastPortrait.Read(Url(Jpeg(64, 0))) is null);
        check("A portrait cut short is refused", WorldCastPortrait.Read(Url(portrait[..^1])) is null);
        check("Only a JPEG data address is a portrait", WorldCastPortrait.Read(null) is null && WorldCastPortrait.Read("https://example.com/a.jpg") is null &&
            WorldCastPortrait.Read("data:image/jpeg;base64,***") is null);
    }
}
