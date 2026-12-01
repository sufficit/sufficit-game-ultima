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
        foreach (var key in _chunks.Keys.ToArray())
        {
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (!WorldEditJournal.TouchesChunk(key.X, key.Z, brushes[i], brushes[i + 1], brushes[i + 2])) continue;
                RemoveChunk(key);
                break;
            }
        }
        InvalidateGrass(brushes);
        SyncWater();
        CutScenery();
        EditRevision++;
    }

    /// <summary>How many edit lists the scene applied, for the measurement probe.</summary>
    internal int EditRevision { get; private set; }
}
