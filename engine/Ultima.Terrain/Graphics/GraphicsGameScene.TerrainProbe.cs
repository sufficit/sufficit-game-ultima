using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// What the terrain-seams scenario reads: the texels and vertices on both sides of the east and north borders of
    /// chunk (0, 0), and the drawn height against the simulated one at each requested point. "null" until those chunks exist.
    /// </summary>
    private string TerrainSeamProbe(JsonElement points)
    {
        if (!_chunks.TryGetValue((0, 0), out var center) || !_chunks.TryGetValue((1, 0), out var east) ||
            !_chunks.TryGetValue((0, 1), out var north)) return "null";
        var json = new StringBuilder("{\"east\":");
        Boundary(json, center, (0, 0), east, (1, 0), true);
        json.Append(",\"north\":");
        Boundary(json, center, (0, 0), north, (0, 1), false);
        json.Append(CultureInfo.InvariantCulture, $",\"vertices\":{center.Mesh!.Primitives[0].Positions.Length},\"wall\":[");
        var ground = _chunks.Values.ToHashSet();
        var first = true;
        foreach (var point in points.EnumerateArray())
        {
            double x = point[0].GetDouble(), z = point[1].GetDouble();
            var hit = Scene.Raycast(new Ray(ToGraphics(x, 100, z), -Vector3.UnitY), 200, ground.Contains);
            // Deposits and water sheets share the chunk's mesh; only its first primitive is the ground.
            for (var skipped = 0; hit is not null && hit.Primitive != hit.Node.Mesh!.Primitives[0] && skipped < 16; skipped++)
                hit = Scene.Raycast(new Ray(ToGraphics(x, hit.Point.Y - .001, z), -Vector3.UnitY), 200, ground.Contains);
            if (hit is null) return "null";
            if (!first) json.Append(',');
            first = false;
            json.Append(CultureInfo.InvariantCulture, $"{{\"visible\":{hit.Point.Y:R},\"simulated\":{BrowserExports.Height(x, z):R}}}");
        }
        return json.Append("]}").ToString();
    }

    private void Boundary(StringBuilder json, Node center, (int X, int Z) centerKey, Node neighbor, (int X, int Z) neighborKey, bool alongX)
    {
        json.Append("{\"center\":");
        Strip(json, center, centerKey, alongX, 1);
        json.Append(",\"neighbor\":");
        Strip(json, neighbor, neighborKey, alongX, 0);
        json.Append(",\"centerEdge\":");
        Edge(json, center, alongX, 1);
        json.Append(",\"neighborEdge\":");
        Edge(json, neighbor, alongX, 0);
        json.Append('}');
    }

    // The two texel rows (or columns) the filter reads at one border, through the transform the material samples with.
    private void Strip(StringBuilder json, Node node, (int X, int Z) key, bool alongX, int edge)
    {
        var (pixels, size) = ChunkPixels(key.X, key.Z);
        var transform = node.Mesh!.Primitives[0].Material!.BaseColorTexture!.Transform!.Value;
        double scale = alongX ? transform.Scale.X : transform.Scale.Y, offset = alongX ? transform.Offset.X : transform.Offset.Y;
        var from = (int)Math.Floor(Math.Clamp((edge * scale + offset) * size - .5, 0, size - 1));
        var span = Math.Min(2, size - from);
        int x = alongX ? from : 0, y = alongX ? 0 : from, width = alongX ? span : size, height = alongX ? size : span;
        var strip = new byte[width * height * 4];
        for (var row = 0; row < height; row++)
            pixels.AsSpan(((y + row) * size + x) * 4, width * 4).CopyTo(strip.AsSpan(row * width * 4));
        json.Append(CultureInfo.InvariantCulture, $"{{\"width\":{size},\"height\":{size},\"uScale\":{transform.Scale.X:R},\"vScale\":{transform.Scale.Y:R},");
        json.Append(CultureInfo.InvariantCulture, $"\"uOffset\":{transform.Offset.X:R},\"vOffset\":{transform.Offset.Y:R},\"x\":{x},\"y\":{y},\"stride\":{width},");
        json.Append("\"pixels\":\"").Append(Convert.ToBase64String(strip)).Append("\"}");
    }

    // Height and normal of the drawn vertices whose texture coordinate lies on the border, by the coordinate along it.
    private static void Edge(StringBuilder json, Node node, bool alongX, int edge)
    {
        var ground = node.Mesh!.Primitives[0];
        var uvs = ground.TexCoords[0];
        var points = new SortedDictionary<float, (float Y, Vector3 Normal)>();
        for (var i = 0; i < ground.Positions.Length; i++)
        {
            if (Math.Abs((alongX ? uvs[i].X : uvs[i].Y) - edge) > 1e-6f) continue;
            points[alongX ? -ground.Positions[i].Z : ground.Positions[i].X] = (ground.Positions[i].Y, ground.Normals![i]);
        }
        json.Append('[');
        var first = true;
        foreach (var (location, (y, normal)) in points)
        {
            if (!first) json.Append(',');
            first = false;
            json.Append(CultureInfo.InvariantCulture, $"{{\"location\":{location:R},\"values\":[{y:R},{normal.X:R},{normal.Y:R},{normal.Z:R}]}}");
        }
        json.Append(']');
    }
}
