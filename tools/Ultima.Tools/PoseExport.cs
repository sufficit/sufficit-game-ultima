using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>
/// Exports authored clips as actor-space rotation deltas for the joints that drive the
/// player skin. A delta is the animated world rotation times the inverse of the rest world
/// rotation, so rigs with different bind orientations can share it. Values are converted
/// from glTF's right-handed space to Babylon's left-handed import space, which mirrors X.
/// </summary>
internal static partial class PoseExport
{
    // Order matches PlayerAuthoredPoses.Joints in the engine.
    internal static readonly string[] Joints =
    [
        "pelvis", "spine_01", "spine_03", "head",
        "clavicle_l", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "foot_l",
        "clavicle_r", "upperarm_r", "lowerarm_r", "hand_r", "thigh_r", "calf_r", "foot_r"
    ];

    internal static int Run(Options options)
    {
        var expected = options.Require("sha256");
        var clips = options.Require("clips").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var rate = options.Double("rate", 15);
        var output = options.Require("output");
        options.Validate(1, 1);
        var source = options.Arguments[0];
        var actual = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(source)));
        if (actual != expected) throw new InvalidDataException($"Source hash {actual} differs from --sha256.");
        var glb = new Glb(source);
        foreach (var clip in clips)
        {
            var frames = Sample(glb, clip, rate, out var duration);
            var path = Path.Combine(output, $"PlayerAuthoredPoses.{TypeName(clip)}.cs");
            File.WriteAllText(path, Render(clip, Path.GetFileName(source), actual, rate, duration, frames));
            Console.WriteLine($"{clip}: {frames.Count} frames, {duration:0.###} s -> {path}");
        }
        return 0;
    }

    // One row per frame: four quaternion components per joint, then the pelvis
    // translation delta in metres. Quaternions are stored as (x, y, z, w).
    private static List<double[]> Sample(Glb glb, string clip, double rate, out double duration)
    {
        var nodes = glb.Metadata["nodes"]!.AsArray();
        var animation = glb.Metadata["animations"]!.AsArray()
            .FirstOrDefault(item => item!["name"]?.GetValue<string>() == clip)
            ?? throw new InvalidDataException($"Clip {clip} is missing.");
        var rig = new Rig(nodes);
        var tracks = Track.Read(glb, animation.AsObject());
        duration = tracks.Max(track => track.Times[^1]);
        var joints = Joints.Select(name => rig.Find(name)).ToArray();
        var restWorld = joints.Select(joint => rig.World(joint, null)).ToArray();
        var pelvisRest = restWorld[0].Translation;
        var count = Math.Max(1, (int)Math.Round(duration * rate));
        var frames = new List<double[]>(count);
        for (var frame = 0; frame < count; frame++)
        {
            var time = Math.Min(duration, frame / rate);
            var pose = tracks.ToDictionary(track => (track.Node, track.Path), track => track.Evaluate(time));
            var row = new double[Joints.Length * 4 + 3];
            for (var i = 0; i < joints.Length; i++)
            {
                var world = rig.World(joints[i], pose);
                Matrix4x4.Decompose(world, out _, out var animated, out _);
                Matrix4x4.Decompose(restWorld[i], out _, out var rest, out _);
                var delta = Quaternion.Normalize(animated * Quaternion.Inverse(rest));
                if (delta.W < 0) delta = Quaternion.Negate(delta);
                // Mirror X: Babylon imports glTF with a 180 degree yaw and a negative Z scale.
                (row[i * 4], row[i * 4 + 1], row[i * 4 + 2], row[i * 4 + 3]) = (delta.X, -delta.Y, -delta.Z, delta.W);
                if (i == 0)
                {
                    var shift = world.Translation - pelvisRest;
                    (row[^3], row[^2], row[^1]) = (-shift.X, shift.Y, shift.Z);
                }
            }
            frames.Add(row);
        }
        return frames;
    }

    private static string TypeName(string clip) => string.Concat(clip.Split('_')
        .Where(part => part.Length > 0 && part != "Loop").Select(part => char.ToUpperInvariant(part[0]) + part[1..]));
}
