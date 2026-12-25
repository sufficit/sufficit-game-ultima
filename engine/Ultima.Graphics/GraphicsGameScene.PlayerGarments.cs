using System.Security.Cryptography;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The player's clothes, as the Babylon.js game dresses its avatar (character-appearance.js): the variant the
    // address asks for (?outfit=hoodie or long-sleeve, from their own verified file), the complexion image nearest the
    // body's tone, the hood, the garment morphs and, for some outfits, a scarf.
    private const string LongSleeveFile = "assets/characters/innerscene-long-sleeve.glb";
    private const string LongSleeveHash = "49a6fb66768f7c7739f097f4dfc224a829c3e0f1f3966e7afa6a7a8f18dc8b3c";
    // Complexion images by mean colour (sRGB); the light one is inside the avatar files.
    private static readonly (string Id, int Tone, string? File, string? Hash)[] SkinImages =
    [
        ("character.skin-light", 0xd99d81, null, null),
        ("character.skin-medium", 0xc3937c, "assets/characters/skins/medium.jpg", "e4eca875121ff87da7fd30535b50d75973c461f9e55cb451574e65cfc0ce9ddb"),
        ("character.skin-dark", 0x60402e, "assets/characters/skins/dark.jpg", "7bd0301ad65bcce517475c3bbf2d9c57de9ebb6d697e8678650c2ecbf997715d"),
    ];
    private string _playerVariant = "shirt";
    private Task<Sufficit.Graphics.Scene?>? _variantAsset;
    private Task<byte[]?>? _skinImageBytes;
    private bool _skinImageApplied;
    private GraphicsPlayerScarf? _playerScarf;

    /// <summary>The garment variant ("shirt", "hoodie" or "long-sleeve"), for the measurement probe.</summary>
    internal string PlayerVariant => _playerVariant;

    /// <summary>Whether the avatar wears a scarf, for the measurement probe.</summary>
    internal bool PlayerScarf => _playerScarf is not null;

    /// <summary>The garment variant the address asks for; another file means another avatar.</summary>
    internal void SetOutfit(string json)
    {
        var variant = json.Trim().Trim('"');
        _playerVariant = variant is "hoodie" or "long-sleeve" ? variant : "shirt";
        _variantAsset = null;
        ResetPlayerSkin();
    }

    // The avatar file of the variant: the shirt shares the cast's file, the others come from the long-sleeve file.
    private Task<Sufficit.Graphics.Scene?> PlayerSkinAsset() => _playerVariant == "shirt"
        ? _castSkinAsset ??= LoadCastSkinAsync()
        : _variantAsset ??= LoadSkinFileAsync(LongSleeveFile, LongSleeveHash);

    // Right after the avatar binds, while it is still in its bind pose: hood, scarf and the complexion image.
    private void DressPlayer(GraphicsCharacterRig rig)
    {
        if (_playerSkin is null) return;
        _playerSkin.ShowHood(_playerVariant == "hoodie");
        var outfit = PlayerOutfit.Select(_playerIdentity);
        // The hoodie replaces the scarf, as in the Babylon.js game.
        _playerScarf = outfit[3] != 0 && _playerVariant != "hoodie" ? GraphicsPlayerScarf.Wear(rig.Root, _playerSkin.Visual, outfit[0]) : null;
        (_skinImageApplied, _eyesApplied) = (false, false);
        var image = NearestSkinImage();
        _skinImageBytes = image.File is { } file && image.Hash is { } hash ? VerifiedBytesAsync(file, hash) : null;
    }

    // Each frame after the avatar's pose: the garment morphs, the scarf and a complexion image that arrived.
    private void WearGarments(double[] placed, double[] cloth, double support)
    {
        if (_playerSkin is null) return;
        PaintEyes();
        _playerSkin.Fabric(placed);
        _playerScarf?.Update(support, PlayerRenderedHeight, cloth[0]);
        if (_skinImageApplied || _skinImageBytes is not { IsCompletedSuccessfully: true, Result: { } bytes }) return;
        var image = NearestSkinImage();
        _playerSkin.UseSkinImage(bytes, image.Tone, image.Id);
        _skinImageApplied = true;
    }

    private (string Id, int Tone, string? File, string? Hash) NearestSkinImage()
    {
        var skin = _packet.Body.Skin;
        double Distance(int tone) => Math.Sqrt(Math.Pow(((tone >> 16) & 255) / 255.0 - skin.Red, 2) +
            Math.Pow(((tone >> 8) & 255) / 255.0 - skin.Green, 2) + Math.Pow((tone & 255) / 255.0 - skin.Blue, 2));
        return SkinImages.MinBy(image => Distance(image.Tone));
    }

    private async Task<byte[]?> VerifiedBytesAsync(string file, string hash)
    {
        if (AssetBase is null) return null;
        _http ??= new HttpClient { BaseAddress = new Uri(AssetBase) };
        try
        {
            var bytes = await _http.GetByteArrayAsync(file + "?h=" + hash);
            return Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(hash, StringComparison.Ordinal) ? bytes : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }
}
