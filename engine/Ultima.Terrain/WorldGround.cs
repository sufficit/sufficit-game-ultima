namespace Ultima.Terrain;

// The ground of one world: its surface, tunnels, colors, edit journal, the ground the camera sees and the trodden
// grass. They share one surface, so they are created and replaced together; two worlds can exist side by side.
internal sealed class WorldGround
{
    private TerrainVisibleGround? _visible;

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

    // Carries the journal's height edits, carves and tunnels to the surface and the volumes.
    internal void SyncGeometry()
    {
        Surface.SetEdits(Edits.EditValues());
        Volumes.Set(Edits.VolumeValues());
    }
}
