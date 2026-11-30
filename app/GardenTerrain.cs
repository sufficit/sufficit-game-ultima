using System.Text.Json.Nodes;
using Ultima.Terrain;

namespace Ultima.Server;

sealed partial class GameWorld
{
    private const int TerrainEditLimit = 16;

    private JsonObject ObserveGardenTerrain(double x, double z, double radius)
    {
        var surface = new TerrainSurface();
        var palette = new TerrainPalette(surface);
        var heights = new List<double>();
        var paints = new List<double>();
        var edits = new List<JsonObject>();
        foreach (var edit in _edits)
        {
            if (!J.TryFloat(edit["x"], out var editX) || !J.TryFloat(edit["z"], out var editZ) ||
                !J.TryFloat(edit["r"], out var size) || !double.IsFinite(size) || size <= 0)
                continue;

            var kind = J.Str(edit["kind"]);
            if (kind == "sculpt" && J.TryFloat(edit["dh"], out var change))
                heights.AddRange([0, editX, editZ, size, change]);
            else if (kind == "carve" && J.TryFloat(edit["y0"], out var floor))
                heights.AddRange([1, editX, editZ, size, floor]);
            else if (kind == "paint" && Array.IndexOf(PaintMaterials, J.Str(edit["mat"])) is >= 0 and var material)
                paints.AddRange([editX, editZ, size, material]);

            if (double.Hypot(editX - x, editZ - z) > radius + size) continue;
            var observation = new JsonObject { ["kind"] = kind };
            foreach (var key in new[] { "rev", "x", "z", "r", "mat", "dh", "y0", "radius" })
                if (edit[key] is { } value) observation[key] = value.DeepClone();
            if (edit["points"] is JsonArray points)
                observation["points"] = J.Arr(points.Select(point => point?.DeepClone()));
            edits.Add(observation);
        }
        surface.SetEdits(heights.ToArray());
        palette.SetPaints(paints.ToArray());

        var path = new JsonArray();
        var step = Math.Min(4, radius / 4);
        for (var index = -6; index <= 6; index++)
        {
            var along = z + index * step;
            var middle = TerrainSurface.PathOffset(along);
            if (!InGarden(middle, along) || double.Hypot(middle - x, along - z) > radius) continue;
            // Sample either side of the procedural path so plans can keep its centre clear.
            var point = Sample(middle, along);
            var sides = new JsonArray();
            foreach (var side in new[] { -3.5, 3.5 })
                if (InGarden(middle + side, along) && double.Hypot(middle + side - x, along - z) <= radius)
                    sides.Add(Sample(middle + side, along));
            point["sides"] = sides;
            path.Add(point);
        }

        var nearby = new JsonArray();
        foreach (var offset in new[] { (0d, 0d), (-1d, 0d), (1d, 0d), (0d, -1d), (0d, 1d) })
        {
            var sampleX = x + offset.Item1 * step;
            var sampleZ = z + offset.Item2 * step;
            if (InGarden(sampleX, sampleZ)) nearby.Add(Sample(sampleX, sampleZ));
        }

        return new JsonObject
        {
            ["mainPath"] = new JsonObject { ["id"] = "main-trail", ["label"] = "Caminho principal do jardim", ["points"] = path },
            ["samples"] = nearby,
            ["surfaceEdits"] = J.Arr(edits.TakeLast(TerrainEditLimit)),
            ["moreSurfaceEdits"] = edits.Count > TerrainEditLimit,
        };

        JsonObject Sample(double sampleX, double sampleZ)
        {
            var y = surface.Height(sampleX, sampleZ);
            return new JsonObject
            {
                ["x"] = J.R(sampleX, 2), ["y"] = J.R(y, 2), ["z"] = J.R(sampleZ, 2),
                ["material"] = palette.MaterialLabel(sampleX, y, sampleZ),
                ["slope"] = J.R(surface.Slope(sampleX, sampleZ, natural: false), 2),
            };
        }
    }
}
