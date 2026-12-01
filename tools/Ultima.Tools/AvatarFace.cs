using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>
/// Gives the Innerscene body its skin, eyes and hair. The body keeps the MakeHuman texture layout and scale,
/// so a MakeHuman skin image maps onto it unchanged and a MakeHuman part (decimetres, origin near the pelvis)
/// fits with one translation. Every part follows the head joint.
/// </summary>
internal static class AvatarFace
{
    // Metres from the MakeHuman origin to the body's: its soles stand on the ground plane.
    private const float DefaultLift = .846f;

    /// <summary>Rebuilds the body normals, embeds the skin image and adds the eyeballs.</summary>
    internal static int Run(Options options)
    {
        var skin = options.Require("skin");
        var eyes = options.Require("eyes");
        var iris = options.Require("eye-texture");
        var offset = Offset(options);
        options.Validate(2, 2);
        var glb = new Glb(options.Arguments[0]);
        var smoothed = GarmentFit.SmoothNormals(glb, "base");
        var body = glb.List("materials").Single(material => Name(material) == "avatar-skin")!["pbrMetallicRoughness"]!;
        body["baseColorTexture"] = new JsonObject { ["index"] = glb.AppendTexture(skin, "avatar-skin") };
        // The image carries the colour; the game multiplies it by the player's skin tone.
        body["baseColorFactor"] = new JsonArray(1, 1, 1, 1);

        var mesh = ObjMesh.Read(eyes, offset);
        var texture = glb.AppendTexture(iris, "avatar-eyes");
        Attach(glb, "avatar-eyes", mesh, mesh.EyeballNormals(out var centre), new JsonObject
        {
            ["pbrMetallicRoughness"] = new JsonObject
            {
                ["baseColorTexture"] = new JsonObject { ["index"] = texture }, ["metallicFactor"] = 0, ["roughnessFactor"] = .22
            },
            // The eyeball sits in the shade of the lids; a little of its own colour keeps the white of the eye readable.
            ["emissiveTexture"] = new JsonObject { ["index"] = texture }, ["emissiveFactor"] = new JsonArray(.22, .22, .22)
        });
        glb.Write(options.Arguments[1]);
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"Smoothed {smoothed} body vertices, embedded the skin and added {mesh.Points.Length} eye vertices at {centre}."));
        return 0;
    }

    /// <summary>Adds one textured part with transparency, such as eyebrows, eyelashes or hair.</summary>
    internal static int Part(Options options)
    {
        var name = options.Require("name");
        // MakeHuman's fitting file and base mesh place the part on the body; its OBJ alone is at its own scale.
        var fitting = options.Get("fitting", "");
        var fitted = fitting.Length > 0 ? MakeHumanFit.Positions(fitting, options.Require("base")) : null;
        var mesh = ObjMesh.Read(options.Require("mesh"), Offset(options), fitted);
        var image = options.Require("texture");
        var alpha = options.Get("alpha", "blend").ToUpperInvariant();
        var roughness = options.Double("roughness", .7);
        var cutoff = options.Double("cutoff", .35);
        var clearance = (float)options.Double("clearance", 0);
        options.Validate(2, 2);
        if (alpha is not ("BLEND" or "MASK")) throw new ArgumentException("--alpha is blend or mask.");
        var glb = new Glb(options.Arguments[0]);
        var lifted = clearance > 0 ? GarmentFit.PushOutside(glb, "base", mesh.Points, clearance) : 0;
        var material = new JsonObject
        {
            ["pbrMetallicRoughness"] = new JsonObject
            {
                ["baseColorTexture"] = new JsonObject { ["index"] = glb.AppendTexture(image, name) },
                ["metallicFactor"] = 0, ["roughnessFactor"] = roughness
            },
            // Strands are flat cards seen from both sides.
            ["alphaMode"] = alpha, ["doubleSided"] = true
        };
        if (alpha == "MASK") material["alphaCutoff"] = cutoff;
        Attach(glb, name, mesh, mesh.SurfaceNormals(), material);
        glb.Write(options.Arguments[1]);
        Console.WriteLine($"Added {name}: {mesh.Points.Length} vertices, {mesh.Triangles.Length / 3} triangles, {lifted} lifted off the skin.");
        return 0;
    }

    private static Vector3 Offset(Options options) =>
        new(0, (float)options.Double("lift", DefaultLift), (float)options.Double("forward", 0));

    // One mesh, material and node of the given name, bound whole to the head joint beside the garments.
    private static void Attach(Glb glb, string name, ObjMesh mesh, Vector3[] normals, JsonObject material)
    {
        if (glb.Meshes.Any(existing => Name(existing) == name)) throw new InvalidDataException($"The avatar already has {name}.");
        var materials = glb.List("materials");
        material["name"] = name;
        materials.Add(material);
        var nodes = glb.List("nodes");
        var skin = nodes.First(node => node?["skin"] is not null)!["skin"]!.GetValue<int>();
        var joints = glb.Metadata["skins"]![skin]!["joints"]!.AsArray();
        var head = Enumerable.Range(0, joints.Count).Single(i => Name(nodes[joints[i]!.GetValue<int>()]) == "head");
        var bound = new ushort[mesh.Points.Length * 4];
        var weights = new float[mesh.Points.Length * 4];
        for (var i = 0; i < mesh.Points.Length; i++) (bound[i * 4], weights[i * 4]) = ((ushort)head, 1);
        glb.Meshes.Add(new JsonObject
        {
            ["name"] = name,
            ["primitives"] = new JsonArray(new JsonObject
            {
                ["attributes"] = new JsonObject
                {
                    ["POSITION"] = glb.SetVectors(mesh.Points, null), ["NORMAL"] = glb.SetVectors(normals, null),
                    ["TEXCOORD_0"] = glb.AppendFloats(mesh.Coordinates, "VEC2"),
                    ["JOINTS_0"] = glb.AppendUShorts(bound, "VEC4"), ["WEIGHTS_0"] = glb.AppendFloats(weights, "VEC4")
                },
                ["indices"] = glb.AppendUShorts(mesh.Triangles, "SCALAR"), ["material"] = materials.Count - 1
            })
        });
        nodes.Add(new JsonObject { ["name"] = name, ["mesh"] = glb.Meshes.Count - 1, ["skin"] = skin });
        var parent = nodes.First(node => node?["children"] is JsonArray children &&
            children.Any(child => nodes[child!.GetValue<int>()]?["skin"] is not null))!;
        parent["children"]!.AsArray().Add(nodes.Count - 1);
    }

    private static string? Name(JsonNode? node) => node?["name"]?.GetValue<string>();
}
