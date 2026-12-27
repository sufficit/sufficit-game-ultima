using System.Text.Json;

namespace Ultima.Terrain;

// The ground of one world: its surface, tunnels, colors, edit journal, the ground the camera sees and the trodden
// grass. They share one surface, so they are created and replaced together; two worlds can exist side by side.
internal sealed class WorldGround
{
    private TerrainVisibleGround? _visible;
    private WorldTunnelGround? _tunnelGround;

    // An authored world starts flat; the other one starts from the generated relief.
    internal WorldGround(bool authored = false)
    {
        Surface = authored ? new TerrainSurface(flatHeight: 0) : new TerrainSurface();
        Volumes = new(Surface);
        Palette = new(Surface);
    }

    internal TerrainSurface Surface { get; }
    internal TerrainVolumes Volumes { get; }
    internal TerrainPalette Palette { get; }
    internal WorldEditJournal Edits { get; } = new();
    internal GrassFootprints Footprints { get; } = new();
    internal TerrainVisibleGround Visible => _visible ??= new(Surface);

    // Height of the drawn ground. Tunnel chunks report the height field for the exterior, or when footY is NaN
    // (no player), and otherwise the floor within reach above footY.
    internal double VisibleHeight(double x, double z, bool exterior, double footY, double reach)
    {
        var (cx, cz) = TerrainVisibleGround.ChunkAt(x, z);
        if (Volumes.InChunk(cx, cz).Length == 0) return Visible.Height(x, z);
        return exterior || double.IsNaN(footY) ? Surface.Height(x, z) : Volumes.Floor(x, z, footY, reach);
    }

    // Camera distance allowed along the unit direction, given the nearest mesh hit already found by the renderer.
    internal double LimitCamera(double x, double y, double z, double dx, double dy, double dz, double length,
        double meshHit, bool tunnels, double footY, double reach)
    {
        if (!tunnels) return PlayerCameraTrace.Limit(x, y, z, dx, dy, dz, length, meshHit, [], Visible);
        var volumes = Volumes.TraceCamera(x, y, z, dx, dy, dz, meshHit, PlayerCameraTrace.Clearance);
        var ground = _tunnelGround ??= new(this);
        ground.FootY = footY;
        ground.Reach = reach;
        return PlayerCameraTrace.Limit(x, y, z, dx, dy, dz, length, meshHit, volumes, ground);
    }

    // Height of the floor within reach above the feet, inside a tunnel or on the surface.
    internal double FloorHeight(double x, double z, double feet, double reach) =>
        Edits.HasTunnels ? Volumes.Floor(x, z, feet, reach) : Surface.Height(x, z);

    // Carries the journal's height edits, carves and tunnels to the surface and the volumes.
    internal void SyncGeometry()
    {
        Surface.SetEdits(Edits.EditValues());
        Volumes.Set(Edits.VolumeValues());
    }

    // Carries the journal's paints to the ground colors; collected water no longer paints.
    internal void SyncPaints(IReadOnlySet<string> collected) => Palette.SetPaints(Edits.PaintValues(collected));

    // Replaces the journal with the server's edit list (JSON array) and reshapes the ground.
    // Returns the dirtied brushes as [x, z, r, changes geometry (0 or 1)] each.
    internal double[] ReplaceEdits(string json)
    {
        using var document = JsonDocument.Parse(json);
        var dirty = Edits.Replace(document.RootElement);
        SyncGeometry();
        return Brushes(dirty);
    }

    // Records one server op (JSON object). Returns its brush, or nothing when it is not a surface edit.
    internal double[] ApplyEdit(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (WorldEditOp.Parse(document.RootElement) is not { } op || !Edits.Record(op)) return [];
        if (op.ChangesGeometry) SyncGeometry();
        return Brushes([op]);
    }

    private static double[] Brushes(IReadOnlyList<WorldEditOp> ops)
    {
        var values = new double[ops.Count * 4];
        for (var i = 0; i < ops.Count; i++)
            (values[i * 4], values[i * 4 + 1], values[i * 4 + 2], values[i * 4 + 3]) = (ops[i].X, ops[i].Z, ops[i].R, ops[i].ChangesGeometry ? 1 : 0);
        return values;
    }

    internal bool HasTunnel(int cx, int cz) => Volumes.InChunk(cx, cz).Length != 0;

    // The mesh of one chunk; the drawn height is remembered unless a tunnel opens it.
    // Heights sampled in earlier frames spare most of the work.
    internal byte[] BuildChunk(int cx, int cz, TerrainMesh.Heights? heights = null)
    {
        var tunnels = Volumes.InChunk(cx, cz);
        if (tunnels.Length != 0)
        {
            Visible.Forget(cx, cz);
            return TerrainVolumeMesh.Build(Surface, Volumes, tunnels, cx, cz);
        }
        var mesh = TerrainMesh.Build(Surface, heights ?? new(Surface, cx, cz));
        Visible.Remember(cx, cz, mesh);
        return mesh;
    }
}
