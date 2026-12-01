using System.Globalization;
using System.Numerics;

namespace Ultima.Tools;

internal static partial class AvatarFace
{
    /// <summary>Both eyeballs as one triangle list, in metres in the body's space.</summary>
    private sealed record EyeMesh(Vector3[] Points, Vector3[] Normals, float[] Coordinates, ushort[] Triangles, Vector3 Centre)
    {
        /// <summary>Reads a MakeHuman eye OBJ: decimetres, quads or triangles of position/texture pairs.</summary>
        internal static EyeMesh Read(string path, Vector3 offset)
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
                    case "v": positions.Add(new Vector3(Number(1), Number(2), Number(3)) * .1f + offset); break;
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
                            return corners[key] = (ushort)(points.Count - 1);
                        }).ToArray();
                        for (var i = 2; i < face.Length; i++) triangles.AddRange([face[0], face[i - 1], face[i]]);
                        break;
                }
            }
            if (points.Count == 0 || triangles.Count == 0) throw new InvalidDataException("The eye mesh has no faces.");

            // Each eyeball is close to a sphere: its normals point away from the centre of its own side.
            Vector3 Middle(bool left) { var side = points.Where(point => point.X > 0 == left).ToArray(); return side.Aggregate(Vector3.Zero, (sum, point) => sum + point) / side.Length; }
            Vector3 leftCentre = Middle(true), rightCentre = Middle(false);
            var normals = points.Select(point => Vector3.Normalize(point - (point.X > 0 ? leftCentre : rightCentre))).ToArray();
            return new([.. points], normals, [.. coordinates], [.. triangles], leftCentre);
        }
    }
}
