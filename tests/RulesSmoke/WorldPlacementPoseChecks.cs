using System.Numerics;
using System.Text.Json;
using Ultima.Terrain;

// Objects of the map are positioned, turned and sized with no scene, page or graphics card.
internal static class WorldPlacementPoseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static double Ground(double x, double z) => x + 10 * z;

        var plain = Read("""{"x":3,"z":4}""", 2);
        check("A placement without a height of its own stands on the ground, with Z mirrored",
            plain.Translation == new Vector3(3, (float)(43 - .02), -4));
        check("A placement without settings keeps the model's size, turn and colour",
            plain.Scale == Vector3.One && plain.Rotation == Quaternion.Identity && plain.Tint == WorldPlacementTransform.White);
        check("A placement at height zero follows the ground and any other height is kept",
            Read("""{"x":3,"y":0,"z":4}""", 2) == plain &&
            Read("""{"x":3,"y":1.5,"z":4}""", 2).Translation.Y == (float)(1.5 - .02));

        const string dressed = """
            {"x":0,"z":0,"scale":2,"rot":1,"parameters":{"scaleX":3,"heightM":5,"tintRgb":255,"rotationY":0.5}}
            """;
        var pose = Read(dressed, 2);
        check("A placement's own settings win over its uniform scale and turn",
            pose.Scale == new Vector3(3, 2.5f, 2) && pose.Tint == 255 &&
            pose.Rotation == Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.5f));
        check("A height in metres is ignored when the model has no height to replace, as in lanterns",
            Read(dressed, double.NaN).Scale == new Vector3(3, 2, 2));
        check("Settings that are not numbers are ignored",
            Read("""{"x":3,"z":4,"scale":"2","parameters":{"scaleX":"3"}}""", 2) == plain &&
            Read("""{"x":3,"z":4,"parameters":null}""", 2) == plain);

        static WorldPlacementPose Read(string json, double height)
        {
            using var document = JsonDocument.Parse(json);
            return WorldPlacementPose.Read(document.RootElement, height, Ground);
        }
    }
}
