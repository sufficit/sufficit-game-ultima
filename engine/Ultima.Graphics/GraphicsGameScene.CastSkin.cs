using System.Security.Cryptography;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Formats.Gltf;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const string CastSkinFile = "assets/characters/innerscene-preview.glb";
    // Same verified Innerscene asset as character-skin-preview.js.
    private const string CastSkinHash = "112a8adc1eeb2198877268a7208e9885f7146d58816eb383105ada7cb1e09ce8";
    private Task<Scene?>? _castSkinAsset;

    private Task<Scene?> LoadCastSkinAsync() => LoadSkinFileAsync(CastSkinFile, CastSkinHash);

    // A verified avatar file: refused when its bytes differ from the signed hash.
    private async Task<Scene?> LoadSkinFileAsync(string file, string hash)
    {
        if (AssetBase is null) return null;
        _http ??= new HttpClient { BaseAddress = new Uri(AssetBase) };
        try
        {
            var bytes = await _http.GetByteArrayAsync(file + "?h=" + hash);
            if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(hash, StringComparison.Ordinal))
                return null;
            var template = GltfReader.Read(bytes);
            GraphicsCastSkin.Prepare(template);
            return template;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidDataException or JsonException)
        {
            return null;
        }
    }

    private void PoseCastSkin(CastMember member, GraphicsCharacterRig rig, double slide, float drop)
    {
        if (!member.SkinAttempted && _castSkinAsset is { IsCompletedSuccessfully: true } asset)
        {
            member.SkinAttempted = true;
            if (asset.Result is { } template && rig.Root.Name is { } name)
            {
                var id = name[("remote-" + CastPrefix).Length..];
                member.Skin = GraphicsCastSkin.Attach(template, rig, PlayerOutfit.CastColors(id), id);
            }
        }
        member.Skin?.Update(member.Actor.Style, slide, drop);
    }
}
