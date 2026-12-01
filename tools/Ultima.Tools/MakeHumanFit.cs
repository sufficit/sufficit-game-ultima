using System.Globalization;
using System.Numerics;

namespace Ultima.Tools;

/// <summary>
/// Places a MakeHuman part on the MakeHuman base mesh from its fitting file. Each part vertex is a weighted
/// mix of three base vertices plus an offset, and the offsets are scaled by how far apart two named base
/// vertices stand on each axis. A part's own OBJ positions are only its authoring pose, at its own scale.
/// </summary>
internal static class MakeHumanFit
{
    /// <summary>Fitted positions in decimetres, one per OBJ vertex, in file order.</summary>
    internal static Vector3[] Positions(string fitting, string baseMesh)
    {
        var body = File.ReadLines(baseMesh).Where(line => line.StartsWith("v ", StringComparison.Ordinal)).Select(line =>
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return new Vector3(Number(parts[1]), Number(parts[2]), Number(parts[3]));
        }).ToArray();
        var scale = Vector3.One;
        var positions = new List<Vector3>();
        var reading = false;
        foreach (var line in File.ReadLines(fitting))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts[0].StartsWith('#')) continue;
            if (parts[0] is "x_scale" or "y_scale" or "z_scale")
            {
                var apart = body[int.Parse(parts[1], CultureInfo.InvariantCulture)] - body[int.Parse(parts[2], CultureInfo.InvariantCulture)];
                var authored = Number(parts[3]);
                switch (parts[0][0])
                {
                    case 'x': scale.X = MathF.Abs(apart.X) / authored; break;
                    case 'y': scale.Y = MathF.Abs(apart.Y) / authored; break;
                    default: scale.Z = MathF.Abs(apart.Z) / authored; break;
                }
            }
            else if (parts[0] == "verts") reading = true;
            else if (reading && parts.Length == 1 && int.TryParse(parts[0], CultureInfo.InvariantCulture, out var exact)) positions.Add(body[exact]);
            else if (reading && parts.Length == 9)
            {
                Vector3 Base(int index) => body[int.Parse(parts[index], CultureInfo.InvariantCulture)];
                positions.Add(Base(0) * Number(parts[3]) + Base(1) * Number(parts[4]) + Base(2) * Number(parts[5]) +
                    new Vector3(Number(parts[6]), Number(parts[7]), Number(parts[8])) * scale);
            }
            else if (reading) break;
        }
        if (positions.Count == 0) throw new InvalidDataException("The fitting file places no vertices.");
        return [.. positions];
    }

    private static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);
}
