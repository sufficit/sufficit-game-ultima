namespace Ultima.Terrain;

/// <summary>
/// The map's marks shown: a disc on each finished cell, and a ring with a line over each running job. It keeps what the
/// view drew for each one and decides which to draw, place or drop; the view only draws, places and removes them.
/// </summary>
/// <param name="drawTile">Draws the disc of a cell, in the colour of its type.</param>
/// <param name="drawRing">Draws the ring of a new job.</param>
/// <param name="drawLine">Draws a job's line, already in the letters the labels have.</param>
/// <param name="place">Puts a mark over the middle of a cell, this far above the ground there.</param>
/// <param name="drop">Removes a mark the view drew.</param>
internal sealed class WorldMapMarkLayer<T>(Func<WorldMapTile, T> drawTile, Func<T> drawRing, Func<string, T> drawLine,
    Action<T, long, long, double> place, Action<T> drop) where T : class
{
    private readonly WorldMapMarks _marks = new();

    /// <summary>What the view drew for each finished cell. Change it only through the layer.</summary>
    internal Dictionary<(long X, long Z), T> Tiles { get; } = [];

    /// <summary>What the view drew for each running job, with its cell. Change it only through the layer.</summary>
    internal Dictionary<string, (long X, long Z, T Ring, T Line)> Jobs { get; } = new(StringComparer.Ordinal);

    /// <summary>Follows the server's whole list of cells.</summary>
    internal void SyncTiles(string json)
    {
        var (changed, gone) = _marks.UpdateTiles(json);
        foreach (var tile in changed)
        {
            var key = (tile.X, tile.Z);
            if (Tiles.TryGetValue(key, out var current)) drop(current);
            var drawn = Tiles[key] = drawTile(tile);
            place(drawn, tile.X, tile.Z, WorldMapTile.Lift);
        }
        foreach (var key in gone)
        {
            if (Tiles.Remove(key, out var drawn)) drop(drawn);
        }
    }

    /// <summary>Follows the server's whole list of jobs. A job keeps its ring, and its line until the text changes.</summary>
    internal void SyncJobs(string json)
    {
        var (changed, gone) = _marks.UpdateJobs(json);
        foreach (var mark in changed)
        {
            var known = Jobs.TryGetValue(mark.Id, out var job);
            if (known && mark.Rewritten) drop(job.Line);
            var ring = known ? job.Ring : drawRing();
            var line = known && !mark.Rewritten ? job.Line : drawLine(mark.Line);
            Jobs[mark.Id] = job = (mark.X, mark.Z, ring, line);
            PlaceJob(job);
        }
        foreach (var id in gone)
        {
            if (!Jobs.Remove(id, out var job)) continue;
            drop(job.Ring);
            drop(job.Line);
        }
    }

    /// <summary>After the ground changed: every mark goes back to its height above it.</summary>
    internal void Settle()
    {
        foreach (var (key, tile) in Tiles) place(tile, key.X, key.Z, WorldMapTile.Lift);
        foreach (var job in Jobs.Values) PlaceJob(job);
    }

    private void PlaceJob((long X, long Z, T Ring, T Line) job)
    {
        place(job.Ring, job.X, job.Z, WorldMapJob.RingLift);
        place(job.Line, job.X, job.Z, WorldMapJob.LineLift);
    }
}
