using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;

namespace Ultima.Terrain;

// The world edit journal (WorldEditJournal) for the renderers: they hand over the server ops and rebuild the chunks
// the returned brushes touch.
internal static partial class BrowserExports
{
    // Replaces the journal with the server's edit list (JSON array) and updates the surface and volumes.
    // Returns the dirtied brushes as [x, z, r, changes geometry (0 or 1)] each.
    [JSExport]
    internal static double[] ReplaceWorldEdits(string json)
    {
        using var document = JsonDocument.Parse(json);
        var dirty = _world.Ground.Edits.Replace(document.RootElement);
        _world.Ground.SyncGeometry();
        return Brushes(dirty);
    }

    // Records one server op (JSON object). Returns its brush, or nothing when it is not a surface edit.
    [JSExport]
    internal static double[] ApplyWorldEdit(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (WorldEditOp.Parse(document.RootElement) is not { } op || !_world.Ground.Edits.Record(op)) return [];
        if (op.ChangesGeometry) _world.Ground.SyncGeometry();
        return Brushes([op]);
    }

    // Applies the painted ground materials, leaving out water already collected (resource ids).
    [JSExport]
    internal static void SyncWorldPaints(string[] collected) => _world.Ground.Palette.SetPaints(_world.Ground.Edits.PaintValues(collected.ToHashSet()));

    [JSExport]
    internal static bool WorldEditTouchesChunk(int cx, int cz, double x, double z, double r) => WorldEditJournal.TouchesChunk(cx, cz, x, z, r);

    // [has height edits, carves or tunnels; has tunnels], as 0 or 1.
    [JSExport]
    internal static double[] WorldEditState() => [_world.Ground.Edits.HasGeometry ? 1 : 0, _world.Ground.Edits.HasTunnels ? 1 : 0];

    // The tunnel flag alone, for the movement and camera traces that read it every frame.
    internal static bool WorldHasTunnels() => _world.Ground.Edits.HasTunnels;

    [JSExport]
    internal static bool WorldCutsScenery(double x, double z) => _world.Ground.Edits.CutsScenery(x, z);

    [JSExport]
    internal static string WorldCarves() => _world.Ground.Edits.CarvesJson();

    // The same excavations for the C# scene, without the JSON round trip.
    internal static IReadOnlyList<WorldEditOp> WorldCarveOps() => _world.Ground.Edits.Carves;

    [JSExport]
    internal static string WorldWaterPaints() => _world.Ground.Edits.WaterPaintsJson();

    private static double[] Brushes(IReadOnlyList<WorldEditOp> ops)
    {
        var values = new double[ops.Count * 4];
        for (var i = 0; i < ops.Count; i++)
            (values[i * 4], values[i * 4 + 1], values[i * 4 + 2], values[i * 4 + 3]) = (ops[i].X, ops[i].Z, ops[i].R, ops[i].ChangesGeometry ? 1 : 0);
        return values;
    }
}
