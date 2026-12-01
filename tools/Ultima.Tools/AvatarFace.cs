using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>
/// Gives the Innerscene body its skin and eyes. The body keeps the MakeHuman texture layout and scale, so a
/// MakeHuman skin image maps onto it unchanged and a MakeHuman eye mesh (decimetres, origin near the pelvis)
/// fits with one translation. Body normals are rebuilt first: the reduced mesh drew the skin in flat patches.
/// </summary>
internal static partial class AvatarFace
{
    // Metres from the MakeHuman origin to the body's: its soles stand on the ground plane.
    private const float DefaultLift = .846f;

    internal static int Run(Options options)
    {
        var skin = options.Require("skin");
        var eyes = options.Require("eyes");
        var iris = options.Require("eye-texture");
        var offset = new Vector3(0, (float)options.Double("lift", DefaultLift), (float)options.Double("forward", 0));
        options.Validate(2, 2);
        var glb = new Glb(options.Arguments[0]);
        if (glb.Meshes.Any(mesh => Name(mesh) == "avatar-eyes")) throw new InvalidDataException("The avatar already has eyes.");

        var smoothed = GarmentFit.SmoothNormals(glb, "base");
        var materials = glb.List("materials");
        var body = materials.Single(material => Name(material) == "avatar-skin")!["pbrMetallicRoughness"]!;
        body["baseColorTexture"] = new JsonObject { ["index"] = glb.AppendTexture(skin, "avatar-skin") };
        // The image carries the colour; the game multiplies it by the player's skin tone.
        body["baseColorFactor"] = new JsonArray(1, 1, 1, 1);

        var mesh = EyeMesh.Read(eyes, offset);
        var eyeTexture = glb.AppendTexture(iris, "avatar-eyes");
        materials.Add(new JsonObject
        {
            ["name"] = "avatar-eyes",
            ["pbrMetallicRoughness"] = new JsonObject
            {
                ["baseColorTexture"] = new JsonObject { ["index"] = eyeTexture }, ["metallicFactor"] = 0, ["roughnessFactor"] = .22
            },
            // The eyeball sits in the shade of the lids; a little of its own colour keeps the white of the eye readable.
            ["emissiveTexture"] = new JsonObject { ["index"] = eyeTexture }, ["emissiveFactor"] = new JsonArray(.22, .22, .22)
        });
        var nodes = glb.List("nodes");
        var skinIndex = nodes.First(node => node?["skin"] is not null)!["skin"]!.GetValue<int>();
        var joints = glb.Metadata["skins"]![skinIndex]!["joints"]!.AsArray();
        var head = Enumerable.Range(0, joints.Count).Single(i => Name(nodes[joints[i]!.GetValue<int>()]) == "head");
        var bound = new ushort[mesh.Points.Length * 4];
        var weights = new float[mesh.Points.Length * 4];
        for (var i = 0; i < mesh.Points.Length; i++) (bound[i * 4], weights[i * 4]) = ((ushort)head, 1);
        glb.Meshes.Add(new JsonObject
        {
            ["name"] = "avatar-eyes",
            ["primitives"] = new JsonArray(new JsonObject
            {
                ["attributes"] = new JsonObject
                {
                    ["POSITION"] = glb.SetVectors(mesh.Points, null), ["NORMAL"] = glb.SetVectors(mesh.Normals, null),
                    ["TEXCOORD_0"] = glb.AppendFloats(mesh.Coordinates, "VEC2"),
                    ["JOINTS_0"] = glb.AppendUShorts(bound, "VEC4"), ["WEIGHTS_0"] = glb.AppendFloats(weights, "VEC4")
                },
                ["indices"] = glb.AppendUShorts(mesh.Triangles, "SCALAR"), ["material"] = materials.Count - 1
            })
        });
        nodes.Add(new JsonObject { ["name"] = "avatar-eyes", ["mesh"] = glb.Meshes.Count - 1, ["skin"] = skinIndex });
        // Beside the garments, under the same parent as the body.
        var parent = nodes.First(node => node?["children"] is JsonArray children &&
            children.Any(child => nodes[child!.GetValue<int>()]?["skin"] is not null))!;
        parent["children"]!.AsArray().Add(nodes.Count - 1);

        glb.Write(options.Arguments[1]);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"Smoothed {smoothed} body vertices, embedded the skin and added {mesh.Points.Length} eye vertices at {mesh.Centre}."));
        return 0;
    }

    private static string? Name(JsonNode? node) => node?["name"]?.GetValue<string>();
}
