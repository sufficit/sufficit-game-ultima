namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// Replaces the world's surface edits (server JSON array) in the engine journal and drops the chunks they touch;
    /// the streaming rebuilds them, nearest first, from the edited surface.
    /// </summary>
    internal void ApplyEdits(string json)
    {
        var brushes = _world.Ground.ReplaceEdits(json);
        // Before the refresh, which decides what the excavations hide and marks the obstacles.
        RelocateScenery(json);
        RefreshEdited(brushes, gradual: true);
    }

    // After the journal changed under these brushes ([x, z, radius, geometry flag] each): the chunks they touch are
    // marked for the streaming to rebuild in place, their grass is dropped, and water and hidden scenery follow the journal.
    private void RefreshEdited(double[] brushes, bool gradual = false)
    {
        RepaintGround(brushes, gradual);
        for (var i = 3; i < brushes.Length; i += 4)
        {
            if (brushes[i] == 0) continue;
            SyncCarveRoofs();
            break;
        }
        SettleMapMarks();
        CutScenery();
        EditRevision++;
    }

    // The ground colors, the chunks and grass under these brushes, and the water surfaces.
    // A whole list (the loading of the map) touches many chunks: they are painted over several frames, keeping the old
    // ground meanwhile. A single edit made during play is built at once, so that the player sees it immediately.
    private void RepaintGround(double[] brushes, bool gradual = false)
    {
        _world.Ground.SyncPaints(_garden.Scatters.Collected);
        _raster = null;
        foreach (var key in _chunks.Keys.ToArray())
        {
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (!WorldEditJournal.TouchesChunk(key.X, key.Z, brushes[i], brushes[i + 1], brushes[i + 2])) continue;
                (gradual ? _repaintChunks : _staleChunks).Add(key);
                break;
            }
        }
        InvalidateGrass(brushes);
        SyncWater();
    }

    /// <summary>How many edit lists the scene applied, for the measurement probe.</summary>
    internal int EditRevision { get; private set; }
}
