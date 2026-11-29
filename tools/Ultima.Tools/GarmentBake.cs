using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal static partial class GarmentBake
{
    private static readonly string[] Targets =
        ["fabric-drape", "fabric-settle", "fabric-forward", "fabric-left", "fabric-right", "fabric-lift", "fabric-drop"];

    internal static int Run(Options options)
    {
        var clearance = options.Double("clearance", 0);
        if (!double.IsFinite(clearance) || clearance is < 0 or > .015)
            throw new ArgumentException("Clearance must be between 0 and 0.015 metres.");
        options.Validate(2, 2);
        var glb = new Glb(options.Arguments[0]);
        var count = 0;
        foreach (var mesh in glb.Meshes)
        {
            var name = mesh?["name"]?.GetValue<string>();
            if (name is not ("outfit-shirt" or "outfit-trousers" or "outfit-hood"))
                continue;
            Bake(glb, mesh!, name, (float)clearance);
            count++;
        }
        if (count == 0) throw new InvalidDataException("No supported skinned garment meshes were found.");
        glb.Write(options.Arguments[1]);
        Console.WriteLine($"Baked {count} garments.");
        return 0;
    }

    private static void Bake(Glb glb, JsonNode mesh, string name, float clearance)
    {
        var primitive = mesh["primitives"]!.AsArray().Single()!;
        var attributes = primitive["attributes"]!;
        var position = attributes["POSITION"]!.GetValue<int>();
        var points = glb.ReadVectors(position);
        var normals = glb.ReadVectors(attributes["NORMAL"]!.GetValue<int>());
        if (points.Length != normals.Length) throw new InvalidDataException($"{name}: position and normal counts differ.");
        // Optional fit revision adds clearance along the authored normals. Body, seams and rig indices stay intact.
        if (clearance > 0)
        {
            for (var i = 0; i < points.Length; i++) points[i] += clearance * normals[i];
            glb.SetVectors(points, position);
        }

        mesh["extras"] ??= new JsonObject();
        BakeFabric(glb, primitive, name, points);
        var names = mesh["extras"]!["targetNames"] as JsonArray ?? [];
        var oldTargets = primitive["targets"] as JsonArray ?? [];
        if (names.Count != oldTargets.Count) throw new InvalidDataException($"{name}: morph names and targets differ.");
        var previous = names.Zip(oldTargets).ToDictionary(pair => pair.First!.GetValue<string>(),
            pair => pair.Second!["POSITION"]!.GetValue<int>());
        var targets = new JsonArray();
        for (var direction = 0; direction < Targets.Length; direction++)
        {
            var target = Targets[direction];
            int? index = previous.TryGetValue(target, out var existing) ? existing : null;
            // Preserve the authored ground-compression shape. A new hood can derive it from the back clearance.
            var offsets = direction == 1 && index is int settle
                ? glb.ReadVectors(settle)
                : points.Select((point, vertex) => Offset(name, point, normals[vertex], direction)).ToArray();
            targets.Add(new JsonObject { ["POSITION"] = glb.SetVectors(offsets, index) });
        }
        primitive["targets"] = targets;
        mesh["weights"] = new JsonArray(Targets.Select(_ => (JsonNode?)JsonValue.Create(0)).ToArray());
        mesh["extras"]!["targetNames"] = new JsonArray(Targets.Select(target => (JsonNode?)JsonValue.Create(target)).ToArray());
    }

    // Directions match the browser morph slots: back, settle, front, left, right, lift, drop.
    // Calculations use double and round once to the GLB's single-precision vertex format.
    private static Vector3 Offset(string name, Vector3 point, Vector3 normal, int direction)
    {
        var x = Math.Abs((double)point.X);
        double y = point.Y, z = point.Z;
        if (direction == 1) return new(0, 0, (float)(.022 * Ease((-.055 - z) / .10)));
        if (direction >= 5) return VerticalOffset(name, x, y, z, normal, direction == 5);
        var lateral = direction >= 3;
        var sign = direction is 0 or 3 ? -1 : 1;
        if (name == "outfit-hood")
        {
            var loose = .044 * HoodMask(y, z);
            return new((float)(lateral ? sign * loose : 0), (float)(loose * (direction == 2 ? .40 : .12)),
                (float)(-loose * (direction == 0 ? 1 : .22)));
        }
        var free = name == "outfit-trousers" ? .027 * TrouserMask(y) : ShirtMask(x, y);
        var exposed = free * Ease(sign * (double)(lateral ? normal.X : normal.Z));
        return new((float)(normal.X * exposed), (float)((normal.Y + .15) * exposed), (float)(normal.Z * exposed));
    }

    private static Vector3 VerticalOffset(string name, double x, double y, double z, Vector3 normal, bool lift)
    {
        var travel = name switch
        {
            "outfit-hood" => .054 * HoodMask(y, z),
            "outfit-trousers" => .037 * TrouserMask(y),
            _ => 1.24 * ShirtMask(x, y)
        };
        // A small normal bias makes space for the edge to slide along the body.
        var clearance = (float)(.19 * travel);
        return new(normal.X * clearance, (float)(travel * (lift ? 1 : -.62)), normal.Z * clearance);
    }

    private static double HoodMask(double y, double z) =>
        Ease((1.426 - y) / .135) * Ease((-.045 - z) / .12);

    private static double TrouserMask(double y) => Ease((.46 - y) / .30);

    private static double ShirtMask(double x, double y)
    {
        var hem = Ease((1.115 - y) / .186) * (1 - Ease((x - .21) / .07));
        var longCuff = Ease((x - .32) / .145);
        var shortCuff = Ease((x - .236) / .068) * Ease((1.315 - y) / .105);
        return Math.Max(.041 * hem, .031 * Math.Max(longCuff, .60 * shortCuff));
    }

    private static double Ease(double value)
    {
        value = Math.Clamp(value, 0, 1);
        return value * value * (3 - 2 * value);
    }
}
