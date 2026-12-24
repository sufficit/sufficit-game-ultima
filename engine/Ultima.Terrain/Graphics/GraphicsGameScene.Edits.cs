namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// Replaces the world's surface edits (server JSON array) in the engine journal and drops the chunks they touch;
    /// the streaming rebuilds them, nearest first, from the edited surface.
    /// </summary>
    internal void ApplyEdits(string json)
    {
        var brushes = BrowserExports.ReplaceWorldEdits(json);
        // Before the refresh, which decides what the excavations hide and marks the obstacles.
        RelocateScenery(json);
        RefreshEdited(brushes);
    }

    // After the journal changed under these brushes ([x, z, radius, geometry flag] each): the chunks they touch are
    // marked for the streaming to rebuild in place, their grass is dropped, and water and hidden scenery follow the journal.
    private void RefreshEdited(double[] brushes)
    {
        foreach (var key in _chunks.Keys.ToArray())
        {
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (!WorldEditJournal.TouchesChunk(key.X, key.Z, brushes[i], brushes[i + 1], brushes[i + 2])) continue;
                _staleChunks.Add(key);
                break;
            }
        }
        InvalidateGrass(brushes);
        SyncWater();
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

    /// <summary>How many edit lists the scene applied, for the measurement probe.</summary>
    internal int EditRevision { get; private set; }
}
