using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // A scenario holds the drawn frames and advances the scene itself, so its measures do not depend on the frame rate.
    private bool _stepped;

    // Advances the given number of 1/60 s frames and holds the scene there; zero gives the frames back to the renderer.
    private string StepProbe(double frames)
    {
        if (!(frames is >= 0 and <= 600)) return "false";
        _stepped = frames > 0;
        for (var frame = 0; frame < (int)frames; frame++) AdvanceFrame(1 / 60d);
        return "true";
    }

    // The dressed avatar's joints in the engine's left-handed coordinates: [x, y, z] in actor space, the world height and
    // the joint's own rotation (the renderer's quaternion, for angles between two readings).
    // args is the list of joint names; a joint the skeleton lacks answers null. target_l and target_r are the gameplay
    // rig's ankles, which the feet follow; skinScale is the avatar's scale.
    private string SkeletonProbe(JsonElement args)
    {
        if (_player is null || _playerSkin is null || args.ValueKind != JsonValueKind.Array) return "null";

        var actor = _player.LocalMatrix;
        var rig = _rigs.GetValueOrDefault(_player);
        var json = new StringBuilder("{");
        foreach (var item in args.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } name) return "null";
            if (json.Length > 1) json.Append(',');
            json.Append('"').Append(JsonEncodedText.Encode(name)).Append("\":");
            var joint = name switch
            {
                "target_l" => rig?.Ankle(0),
                "target_r" => rig?.Ankle(1),
                _ => _playerSkin.Bone(name),
            };
            if (joint is not null)
            {
                var (local, turn) = (_playerSkin.ActorTranslation(joint), joint.Rotation);
                json.Append(CultureInfo.InvariantCulture, $"[{local.X:R},{local.Y:R},{-local.Z:R},{Vector3.Transform(local, actor).Y:R},");
                json.Append(CultureInfo.InvariantCulture, $"{turn.X:R},{turn.Y:R},{turn.Z:R},{turn.W:R}]");
            }
            else json.Append("null");
        }
        if (json.Length > 1) json.Append(',');
        json.Append(CultureInfo.InvariantCulture, $"\"skinScale\":{_playerSkin.Visual.Scale.Y:R}");
        return json.Append('}').ToString();
    }
}
