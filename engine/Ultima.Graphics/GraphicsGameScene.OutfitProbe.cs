using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The placement of the last posed frame (PlayerSkinPlacement), kept for the readings below.
    private double[]? _playerPlaced;

    // The outfit's four values as the Babylon.js game reports them: three colours and whether a scarf is worn.
    private string OutfitColors()
    {
        var outfit = PlayerOutfit.Select(_playerIdentity);
        if (_playerVariant == "hoodie") outfit[3] = 0;
        return $"[{string.Join(',', outfit)}]";
    }

    // The dressed body in one reading: its place and pitch, the head and pelvis, the scarf and the fabric weights.
    private string OutfitPoseProbe()
    {
        if (_player is null || _playerSkin is not { } skin || skin.ActorTranslation("head") is not { } head ||
            skin.ActorTranslation("pelvis") is not { } pelvis) return "null";
        var actor = _player.LocalMatrix;
        var pitch = _playerPlaced is { } placed ? placed[5] : 0;
        var (headY, pelvisY) = (Vector3.Transform(head, actor).Y, Vector3.Transform(pelvis, actor).Y);
        return string.Create(CultureInfo.InvariantCulture,
            $"{{\"x\":{_sim.X:R},\"y\":{actor.Translation.Y:R},\"z\":{_sim.Z:R},\"pitch\":{pitch:R},\"headY\":{headY:R},") +
            string.Create(CultureInfo.InvariantCulture,
            $"\"pelvisY\":{pelvisY:R},\"pelvisOffset\":{MathF.Sqrt(pelvis.X * pelvis.X + pelvis.Z * pelvis.Z):R},") +
            $"\"scarf\":{(PlayerScarf ? "true" : "false")},\"fabric\":[{Weights(0)},{Weights(1)}]}}";

        string Weights(int slot) => skin.FabricWeights(slot) is { } weights
            ? $"[{string.Join(',', weights.Select(weight => weight.ToString("R", CultureInfo.InvariantCulture)))}]" : "null";
    }

    // The drawn layers by material name, with what the garments must keep: own geometry, opacity and drape target.
    private string OutfitLayersProbe()
    {
        if (_playerSkin is null) return "null";
        var layers = _playerSkin.Layers().ToArray();
        var body = layers.FirstOrDefault(layer => layer.Name == "avatar-skin").Primitive;
        return "{" + string.Join(',', layers.DistinctBy(layer => layer.Name).Select(layer =>
            $"\"{JsonEncodedText.Encode(layer.Name)}\":{{\"indices\":{layer.Primitive.GetTriangleIndices().Length}," +
            $"\"sameGeometry\":{(ReferenceEquals(layer.Primitive.Positions, body?.Positions) ? "true" : "false")}," +
            $"\"opaque\":{(layer.Primitive.Material?.AlphaMode == AlphaMode.Opaque ? "true" : "false")}," +
            $"\"morph\":\"{JsonEncodedText.Encode(layer.Primitive.Targets.FirstOrDefault()?.Name ?? "")}\"}}")) + "}";
    }

    // The triangle indices of one layer, for checks of its seams.
    private string OutfitIndicesProbe(JsonElement args)
    {
        if (_playerSkin is null || args.GetArrayLength() == 0 || args[0].GetString() is not { } name) return "null";
        var primitive = _playerSkin.Layers().FirstOrDefault(layer => layer.Name == name).Primitive;
        return primitive is null ? "null" : $"[{string.Join(',', primitive.GetTriangleIndices())}]";
    }

    // The lowest drawn point of each part that touches the floor when lying on the back, in metres above the floor.
    private string RestingGapsProbe()
    {
        if (_playerSkin is null) return "null";
        string[] names = ["head", "back", "hips", "leftHand", "rightHand", "leftHeel", "rightHeel"];
        var gaps = new float[names.Length];
        Array.Fill(gaps, float.PositiveInfinity);
        _playerSkin.VisitVertices(point =>
        {
            // The engine's actor space looks along +Z; the renderer mirrors it.
            var (x, z) = (point.X, -point.Z);
            var gap = point.Y + (float)PlayerSimulation.StandGap;
            if (z < -.57f) Consider(0);
            if (Math.Abs(x) < .17f && z is > -.48f and < -.28f) Consider(1);
            if (Math.Abs(x) < .17f && Math.Abs(z) < .14f) Consider(2);
            if (z is > -.09f and < .19f && x < -.25f) Consider(3);
            if (z is > -.09f and < .19f && x > .25f) Consider(4);
            if (z > .77f) Consider(x < 0 ? 5 : 6);

            void Consider(int part) => gaps[part] = Math.Min(gaps[part], gap);
        });
        var json = new StringBuilder("{");
        for (var i = 0; i < names.Length; i++)
        {
            if (i > 0) json.Append(',');
            json.Append('"').Append(names[i]).Append("\":")
                .Append(float.IsFinite(gaps[i]) ? gaps[i].ToString("R", CultureInfo.InvariantCulture) : "null");
        }
        return json.Append('}').ToString();
    }
}
