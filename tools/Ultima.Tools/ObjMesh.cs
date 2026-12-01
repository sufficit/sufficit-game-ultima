using System.Globalization;
using System.Numerics;

namespace Ultima.Tools;

/// <summary>A MakeHuman OBJ as one triangle list in metres, in the avatar body's space.</summary>
internal sealed record ObjMesh(Vector3[] Points, float[] Coordinates, ushort[] Triangles)
{
    /// <summary>Reads quads or triangles of position/texture pairs. MakeHuman works in decimetres.</summary>
    /// <param name="fitted">Positions in decimetres that replace the file's own, one per vertex in file order.</param>
    internal static ObjMesh Read(string path, Vector3 offset, Vector3[]? fitted = null)
    {
        List<Vector3> positions = [], points = [];
        List<Vector2> texture = [];
        List<float> coordinates = [];
        List<ushort> triangles = [];
        var corners = new Dictionary<(int, int), ushort>();
        foreach (var line in File.ReadLines(path))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;
            float Number(int index) => float.Parse(parts[index], CultureInfo.InvariantCulture);
            switch (parts[0])
            {
                case "v":
                    if (fitted is not null && positions.Count >= fitted.Length) throw new InvalidDataException("The fitting places fewer vertices than the mesh has.");
                    positions.Add((fitted?[positions.Count] ?? new Vector3(Number(1), Number(2), Number(3))) * .1f + offset);
                    break;
                case "vt": texture.Add(new(Number(1), Number(2))); break;
                case "f":
                    var face = parts.Skip(1).Select(part =>
                    {
                        var pair = part.Split('/');
                        var key = (int.Parse(pair[0], CultureInfo.InvariantCulture) - 1, int.Parse(pair[1], CultureInfo.InvariantCulture) - 1);
                        if (corners.TryGetValue(key, out var known)) return known;
                        points.Add(positions[key.Item1]);
                        // OBJ texture rows count from the bottom; glTF counts from the top.
                        coordinates.AddRange([texture[key.Item2].X, 1 - texture[key.Item2].Y]);
                        return corners[key] = checked((ushort)(points.Count - 1));
                    }).ToArray();
                    for (var i = 2; i < face.Length; i++) triangles.AddRange([face[0], face[i - 1], face[i]]);
                    break;
            }
        }
        if (points.Count == 0 || triangles.Count == 0) throw new InvalidDataException("The mesh has no faces.");
        return new([.. points], [.. coordinates], [.. triangles]);
    }

    /// <summary>Area-weighted normals shared by corners at the same place, so texture seams stay smooth.</summary>
    internal Vector3[] SurfaceNormals()
    {
        var sums = new Dictionary<Vector3, Vector3>();
        for (var i = 0; i < Triangles.Length; i += 3)
        {
            Vector3 a = Points[Triangles[i]], b = Points[Triangles[i + 1]], c = Points[Triangles[i + 2]];
            var normal = Vector3.Cross(b - a, c - a);
            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c]) sums[corner] = sums.GetValueOrDefault(corner) + normal;
        }
        return Points.Select(point => sums[point].LengthSquared() > 0 ? Vector3.Normalize(sums[point]) : Vector3.UnitY).ToArray();
    }

    /// <summary>Normals of two eyeballs: each points away from the centre of its own side.</summary>
    internal Vector3[] EyeballNormals(out Vector3 leftCentre)
    {
        Vector3 Middle(bool left)
        {
            var side = Points.Where(point => point.X > 0 == left).ToArray();
            return side.Aggregate(Vector3.Zero, (sum, point) => sum + point) / side.Length;
        }
        var (left, right) = (Middle(true), Middle(false));
        leftCentre = left;
        return Points.Select(point => Vector3.Normalize(point - (point.X > 0 ? left : right))).ToArray();
    }
}
