using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The dressed avatar's joints in the engine's left-handed coordinates: [x, y, z] in actor space and the world height.
    // args is the list of joint names; a joint the skeleton lacks answers null.
    private string SkeletonProbe(JsonElement args)
    {
        if (_player is null || _playerSkin is null || args.ValueKind != JsonValueKind.Array) return "null";

        var actor = _player.LocalMatrix;
        var json = new StringBuilder("{");
        foreach (var item in args.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } name) return "null";
            if (json.Length > 1) json.Append(',');
            json.Append('"').Append(JsonEncodedText.Encode(name)).Append("\":");
            if (_playerSkin.ActorTranslation(name) is { } local)
                json.Append(CultureInfo.InvariantCulture, $"[{local.X:R},{local.Y:R},{-local.Z:R},{Vector3.Transform(local, actor).Y:R}]");
            else json.Append("null");
        }
        return json.Append('}').ToString();
    }
}
