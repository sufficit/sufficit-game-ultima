namespace Ultima.Terrain;

/// <summary>
/// The line drawn through the tunnel points chosen so far. It keeps what the view drew for each piece and says which to
/// draw and remove; a piece that did not change stays as drawn.
/// </summary>
/// <param name="draw">Draws one piece of the line.</param>
/// <param name="drop">Removes a piece the view drew.</param>
internal sealed class WorldTunnelGuideLayer<T>(Func<WorldTunnelGuide.Segment, T> draw, Action<T> drop) where T : class
{
    private List<(WorldTunnelGuide.Segment Segment, T Drawn)> _drawn = [];

    /// <summary>Pieces drawn.</summary>
    internal int Count => _drawn.Count;

    /// <summary>Shows the line through these ground points, in order; no points show none.</summary>
    internal void Show(IReadOnlyList<WorldTunnelGuide.Point> points)
    {
        var former = _drawn;
        _drawn = [];
        foreach (var segment in WorldTunnelGuide.Segments(points))
        {
            var kept = former.FindIndex(item => item.Segment == segment);
            if (kept < 0)
            {
                _drawn.Add((segment, draw(segment)));
                continue;
            }
            _drawn.Add(former[kept]);
            former.RemoveAt(kept);
        }
        foreach (var (_, drawn) in former) drop(drawn);
    }

    /// <summary>Removes the line, as when the tool changes.</summary>
    internal void Clear() => Show([]);
}
