namespace Ultima.Terrain;

/// <summary>
/// The marks of the server's map, finished cells and running jobs: which to show, where each one stands and which
/// line to write again. Every view draws the same marks. It uses no renderer type.
/// </summary>
internal sealed class WorldMapMarks
{
    private readonly WorldMarkList<(long X, long Z), WorldMapTile> _tiles = new(tile => (tile.X, tile.Z));
    private readonly WorldMarkList<string, WorldMapJob> _jobs = new(job => job.Id);
    private readonly Dictionary<string, string> _lines = new(StringComparer.Ordinal);

    /// <summary>A job to show: its cell, its line and whether that line is new or different.</summary>
    internal readonly record struct JobMark(string Id, long X, long Z, string Line, bool Rewritten);

    /// <summary>Takes the server's whole list of cells. Cells of a type that leaves no mark count as gone.</summary>
    internal (List<WorldMapTile> Changed, List<(long X, long Z)> Gone) UpdateTiles(string json) =>
        _tiles.Update(WorldMapTile.ReadAll(json).Where(tile => WorldMapTile.Color(tile.Type) is not null));

    /// <summary>Takes the server's whole list of jobs.</summary>
    internal (List<JobMark> Changed, List<string> Gone) UpdateJobs(string json)
    {
        var (jobs, gone) = _jobs.Update(WorldMapJob.ReadAll(json));
        var changed = new List<JobMark>(jobs.Count);
        foreach (var job in jobs)
        {
            var line = WorldMapJob.Line(WorldLabelFont.Plain(job.Owner, WorldMapJob.OwnerLimit).Trim(), job.Percent);
            var rewritten = !_lines.TryGetValue(job.Id, out var current) || current != line;
            _lines[job.Id] = line;
            changed.Add(new(job.Id, job.X, job.Z, line, rewritten));
        }
        foreach (var id in gone) _lines.Remove(id);
        return (changed, gone);
    }

    /// <summary>The middle of a cell, this far above the ground there, in engine axes.</summary>
    internal static (double X, double Y, double Z) Place(long cx, long cz, double lift, Func<double, double, double> ground)
    {
        var (x, z) = TerrainMapGrid.CellCenter(cx, cz);
        return (x, ground(x, z) + lift, z);
    }
}
