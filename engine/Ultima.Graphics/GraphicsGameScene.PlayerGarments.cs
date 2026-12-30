using System.Security.Cryptography;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The player's clothes, as the Babylon.js game dresses its avatar (character-appearance.js): the variant the
    // address asks for (?outfit=hoodie or long-sleeve, from their own verified file), the complexion image nearest the
    // body's tone, the hood, the garment morphs and, for some outfits, a scarf.
    private const string LongSleeveFile = "assets/characters/innerscene-long-sleeve.glb";
    private const string LongSleeveHash = "49a6fb66768f7c7739f097f4dfc224a829c3e0f1f3966e7afa6a7a8f18dc8b3c";
    // Complexion images in the order of WorldPlayerGarments.Complexions; the light one is inside the avatar files.
    private static readonly (string Id, string? File, string? Hash)[] SkinImages =
    [
        ("character.skin-light", null, null),
        ("character.skin-medium", "assets/characters/skins/medium.jpg", "e4eca875121ff87da7fd30535b50d75973c461f9e55cb451574e65cfc0ce9ddb"),
        ("character.skin-dark", "assets/characters/skins/dark.jpg", "7bd0301ad65bcce517475c3bbf2d9c57de9ebb6d697e8678650c2ecbf997715d"),
    ];
    private string _playerVariant = WorldPlayerGarments.Shirt;
    private Task<Sufficit.Graphics.Scene?>? _variantAsset;
    private Task<byte[]?>? _skinImageBytes;
    private bool _skinImageApplied;

    /// <summary>The garment variant ("shirt", "hoodie" or "long-sleeve"), for the measurement probe.</summary>
    internal string PlayerVariant => _playerVariant;

    /// <summary>Whether the avatar wears a scarf, for the measurement probe.</summary>
    internal bool PlayerScarf => _playerAvatar?.Scarf is not null;

    /// <summary>The garment variant the address asks for; another file means another avatar.</summary>
    internal void SetOutfit(string json)
    {
        _playerVariant = WorldPlayerGarments.Variant(json);
        _variantAsset = null;
        ResetPlayerSkin();
    }

    // The avatar file of the variant: the shirt shares the cast's file, the others come from the long-sleeve file.
    private Task<Sufficit.Graphics.Scene?> PlayerSkinAsset() => _playerVariant == WorldPlayerGarments.Shirt
        ? _castSkinAsset ??= LoadCastSkinAsync()
        : _variantAsset ??= LoadSkinFileAsync(LongSleeveFile, LongSleeveHash);

    // Right after the avatar binds, while it is still in its bind pose: hood, scarf and the complexion image.
    private void DressPlayer(GraphicsCharacterRig rig)
    {
        if (_playerAvatar is null || _playerSkin is null) return;
        _playerSkin.ShowHood(WorldPlayerGarments.HasHood(_playerVariant));
        var outfit = PlayerOutfit.Select(_playerIdentity);
        _playerAvatar.Scarf = WorldPlayerGarments.HasScarf(_playerVariant, outfit) ? GraphicsPlayerScarf.Wear(rig.Root, _playerSkin.Visual, outfit[0]) : null;
        (_skinImageApplied, _eyesApplied) = (false, false);
        var image = SkinImages[NearestComplexion()];
        _skinImageBytes = image.File is { } file && image.Hash is { } hash ? VerifiedBytesAsync(file, hash) : null;
    }

    // Each frame after the avatar's pose: the eye and complexion images that arrived.
    private void WearGarments()
    {
        if (_playerSkin is null) return;
        PaintEyes();
        if (_skinImageApplied || _skinImageBytes is not { IsCompletedSuccessfully: true, Result: { } bytes }) return;
        var nearest = NearestComplexion();
        _playerSkin.UseSkinImage(bytes, WorldPlayerGarments.Complexions[nearest], SkinImages[nearest].Id);
        _skinImageApplied = true;
    }

    private int NearestComplexion()
    {
        var skin = _packet.Body.Skin;
        return WorldPlayerGarments.Complexion(skin.Red, skin.Green, skin.Blue);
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
