using System.Text;
using System.Text.Json;

namespace Ultima.Terrain;

// The surface edits of the world (sculpts, paints, carves, tunnels) and how they reach the engine: the height edits and
// volumes for the surface, the paints for the palette, and which chunks each edit dirties. Both renderers use it.
internal sealed partial class WorldEditJournal
{
    private static readonly string[] PaletteMaterials = ["grass", "dirt", "sand", "rock", "snow", "water"];
    private const double Chunk = TerrainSurface.Chunk;
    // An edit outside a mesh still changes the filtering band and the slope sampling of the neighbour texture.
    private const double TextureMargin = (4 + 1) * Chunk / 128 + .7;

    private readonly List<WorldEditOp> _sculpts = [], _paints = [], _carves = [], _tunnels = [];

    internal bool HasTunnels => _tunnels.Count > 0;

    internal bool HasGeometry => _sculpts.Count > 0 || _carves.Count > 0 || _tunnels.Count > 0;

    internal IReadOnlyList<WorldEditOp> Carves => _carves;

    // Replaces the journal; returns the edits removed or added, which are the ones that dirty chunks. A reloaded map
    // repeats most edits: those stay clean, so the ground and the grass over them are not rebuilt.
    internal List<WorldEditOp> Replace(JsonElement edits)
    {
        WorldEditOp[] sculpts = [.. _sculpts], paints = [.. _paints], carves = [.. _carves], tunnels = [.. _tunnels];
        _sculpts.Clear(); _paints.Clear(); _carves.Clear(); _tunnels.Clear();
        if (edits.ValueKind == JsonValueKind.Array)
            foreach (var element in edits.EnumerateArray())
                if (WorldEditOp.Parse(element) is { } op) Record(op);
        var dirty = new List<WorldEditOp>();
        AddChanged(dirty, sculpts, _sculpts);
        AddChanged(dirty, paints, _paints);
        AddChanged(dirty, carves, _carves);
        AddChanged(dirty, tunnels, _tunnels);
        return dirty;
    }

    // Edits of one kind apply in order, so only the equal start and the equal end of both lists count as unchanged.
    private static void AddChanged(List<WorldEditOp> dirty, WorldEditOp[] before, List<WorldEditOp> after)
    {
        var shared = Math.Min(before.Length, after.Count);
        var start = 0;
        while (start < shared && before[start].Json == after[start].Json) start++;
        var end = 0;
        while (end < shared - start && before[^(end + 1)].Json == after[^(end + 1)].Json) end++;
        for (var i = start; i < before.Length - end; i++) dirty.Add(before[i]);
        for (var i = start; i < after.Count - end; i++) dirty.Add(after[i]);
    }

    internal bool Record(WorldEditOp op)
    {
        var list = op.Kind switch { "sculpt" => _sculpts, "paint" => _paints, "carve" => _carves, "tunnel" => _tunnels, _ => null };
        list?.Add(op);
        return list is not null;
    }

    // Height edits for TerrainSurface.SetEdits: [0, x, z, r, dh] per sculpt, [1, x, z, r, y0] per carve.
    internal double[] EditValues()
    {
        var values = new List<double>((_sculpts.Count + _carves.Count) * 5);
        foreach (var op in _sculpts) values.AddRange([0, op.X, op.Z, op.R, op.Dh]);
        foreach (var op in _carves) values.AddRange([1, op.X, op.Z, op.R, op.Y0]);
        return [.. values];
    }

    // Volumes for TerrainVolumes.Set: radius, point count, then the points.
    internal double[] VolumeValues()
    {
        var values = new List<double>();
        foreach (var op in _tunnels)
        {
            values.Add(op.Radius);
            values.Add(op.Points.Length / 3);
            values.AddRange(op.Points);
        }
        return [.. values];
    }

    // Paints for TerrainPalette.SetPaints: [x, z, r, material]; collected water no longer paints the ground.
    internal double[] PaintValues(IReadOnlySet<string> collected)
    {
        var values = new List<double>(_paints.Count * 4);
        foreach (var op in _paints)
        {
            if (op.Material == "water" && collected.Contains(op.ResourceId("water"))) continue;
            var material = Array.IndexOf(PaletteMaterials, op.Material);
            if (material >= 0) values.AddRange([op.X, op.Z, op.R, material]);
        }
        return [.. values];
    }

    // The water brushes still in the world.
    internal IEnumerable<WorldEditOp> Water(IReadOnlySet<string> collected) =>
        _paints.Where(op => op.Material == "water" && !collected.Contains(op.ResourceId("water")));

    internal static bool TouchesChunk(int cx, int cz, double x, double z, double r)
    {
        var reach = Chunk / 2 + r + TextureMargin;
        return Math.Abs(cx * Chunk - x) <= reach && Math.Abs(cz * Chunk - z) <= reach;
    }

    // Scattered scenery inside a carve, or under a paint that clears it, is cut away.
    internal bool CutsScenery(double x, double z) => _carves.Any(op => Covers(op, x, z)) || _paints.Any(op => op.Clears && Covers(op, x, z));

    private static bool Covers(WorldEditOp op, double x, double z) => Math.Sqrt((x - op.X) * (x - op.X) + (z - op.Z) * (z - op.Z)) < op.R;

    // The server objects of the water paints, for the renderer's water surfaces.
    internal string WaterPaintsJson() => JsonArray(_paints.Where(op => op.Material == "water"));

    internal string CarvesJson() => JsonArray(_carves);

    private static string JsonArray(IEnumerable<WorldEditOp> ops)
    {
        var json = new StringBuilder("[");
        foreach (var op in ops) json.Append(json.Length > 1 ? "," : "").Append(op.Json);
        return json.Append(']').ToString();
    }
}
