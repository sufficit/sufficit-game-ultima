namespace Ultima.Terrain;

/// <summary>
/// The rock roofs drawn over closed excavations. It keeps what the view drew for each roof and says which to draw, show,
/// hide and remove; a roof that did not change stays as drawn.
/// </summary>
/// <param name="roofs">The roofs of the garden.</param>
/// <param name="draw">Draws a roof where it stands.</param>
/// <param name="show">Shows or hides a roof the view drew.</param>
/// <param name="drop">Removes a roof the view drew.</param>
internal sealed class WorldCarveRoofLayer<T>(WorldCarveRoofs roofs, Func<WorldCarveRoof, T> draw, Action<T, bool> show,
    Action<T> drop) where T : class
{
    private List<(WorldCarveRoof Roof, T Drawn)> _drawn = [];

    /// <summary>Roofs drawn and not hidden.</summary>
    internal int Shown => _drawn.Count(item => item.Roof.Shown);

    /// <summary>Follows the excavations of the journal. Every roof shows until <see cref="Refresh"/>.</summary>
    internal void Sync(IEnumerable<WorldEditOp> carves, TerrainSurface surface)
    {
        roofs.Sync(carves, surface);
        var former = _drawn;
        _drawn = new(roofs.All.Count);
        foreach (var roof in roofs.All)
        {
            var kept = former.FindIndex(item => Same(item.Roof, roof));
            if (kept < 0)
            {
                _drawn.Add((roof, draw(roof)));
                continue;
            }
            var drawn = former[kept].Drawn;
            former.RemoveAt(kept);
            show(drawn, true);
            _drawn.Add((roof, drawn));
        }
        foreach (var (_, drawn) in former) drop(drawn);
    }

    /// <summary>Hides the roofs already collected and shows the others.</summary>
    internal void Refresh(IReadOnlySet<string> collected)
    {
        roofs.Refresh(collected);
        foreach (var (roof, drawn) in _drawn) show(drawn, roof.Shown);
    }

    private static bool Same(WorldCarveRoof a, WorldCarveRoof b) =>
        a.Id == b.Id && a.Radius == b.Radius && a.Translation == b.Translation;
}
