using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal static partial class PoseExport
{
    /// <summary>One animation channel with linear or step sampling.</summary>
    private sealed record Track(int Node, string Path, float[] Times, float[][] Values, bool Step)
    {
        internal static List<Track> Read(Glb glb, JsonObject animation)
        {
            var samplers = animation["samplers"]!.AsArray();
            var tracks = new List<Track>();
            foreach (var channel in animation["channels"]!.AsArray())
            {
                var target = channel!["target"]!;
                var path = target["path"]!.GetValue<string>();
                if (path is not ("translation" or "rotation" or "scale")) continue;
                var sampler = samplers[channel["sampler"]!.GetValue<int>()]!;
                var interpolation = sampler["interpolation"]?.GetValue<string>() ?? "LINEAR";
                if (interpolation == "CUBICSPLINE") throw new InvalidDataException("Cubic spline clips are not supported.");
                var times = glb.ReadFloats(sampler["input"]!.GetValue<int>()).Select(row => row[0]).ToArray();
                tracks.Add(new(target["node"]!.GetValue<int>(), path, times,
                    glb.ReadFloats(sampler["output"]!.GetValue<int>()), interpolation == "STEP"));
            }
            return tracks;
        }

        internal float[] Evaluate(double time)
        {
            if (time <= Times[0]) return Values[0];
            if (time >= Times[^1]) return Values[^1];
            var next = Array.FindIndex(Times, value => value > time);
            var previous = next - 1;
            if (Step) return Values[previous];
            var t = (float)((time - Times[previous]) / (Times[next] - Times[previous]));
            var a = Values[previous];
            var b = Values[next];
            if (Path != "rotation") return a.Select((value, i) => value + (b[i] - value) * t).ToArray();
            var q = Quaternion.Slerp(new(a[0], a[1], a[2], a[3]), new(b[0], b[1], b[2], b[3]), t);
            return [q.X, q.Y, q.Z, q.W];
        }
    }
}
