using Ultima.Terrain;

// The engine keeps the tiles of grass around the player with no scene, page or graphics card.
internal static class WorldCoverLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var dropped = new List<string>();
        var shown = new Dictionary<string, bool>();
        var lawn = WorldCoverRing.Lawn(10);
        var layer = new WorldCoverLayer<string>(dropped.Add, (name, visible) => shown[name] = visible);

        check("A cover layer asks first for the player's tile", layer.Advance(lawn, 1, 1) == (0, 0));
        layer.Keep((0, 0), null);
        check("A tile where nothing grows is not asked for again",
            layer.Advance(lawn, 1, 1) is { } next && next != (0, 0) && layer is { Empty: 1, Drawn: 0 });

        layer.Keep((1, 0), "inside");
        layer.Keep((3, 0), "edge");
        layer.Keep((4, 0), "far");
        layer.Advance(lawn, 0, 0);
        check("A cover layer shows the tiles within reach and hides the edge", shown["inside"] && !shown["edge"]);
        check("A cover layer drops only the tile left behind",
            dropped.SequenceEqual(["far"]) && !shown.ContainsKey("far") && layer.Drawn == 2);

        layer.Invalidate(lawn, []);
        check("An edit without brushes drops no cover", layer.Drawn == 2);
        layer.Refresh(lawn, 0, 0);
        check("A changed ground chunk drops the cover over it",
            dropped.Contains("inside") && !layer.Tiles.ContainsKey((0, 0)) && !layer.Tiles.ContainsKey((1, 0)));

        dropped.Clear();
        layer.Clear();
        layer.Keep((0, 0), "edited");
        layer.Invalidate(lawn, [2, 2, 1, 0]);
        check("An edit drops the cover under its brush", dropped.Contains("edited") && layer.Tiles.Count == 0);

        var far = WorldCoverRing.Far(60);
        layer.Keep((0, 0), "distant");
        layer.AdvanceFar(far, 12, 12, 27, 60);
        var hidden = !shown["distant"];
        layer.AdvanceFar(far, 12, 12, 26, 60);
        check("Far cover shows only where the near grass shrinks", hidden && shown["distant"]);
    }
}
