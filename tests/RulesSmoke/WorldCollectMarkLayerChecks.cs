using Ultima.Terrain;

internal static class WorldCollectMarkLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var dropped = new List<string>();
        var layer = new WorldCollectMarkLayer<string>(dropped.Add);
        var thing = new WorldCollectPreview(false, 1, 2, 3, 1.1, 0);
        var soil = new WorldCollectPreview(true, 4, 5, 6, 1, .5);

        layer.Clear();
        check("No collection mark leaves nothing to remove", dropped.Count == 0 && layer.Object is null && layer.Ring is null);
        layer.Show(thing, "log#1", "first");
        check("The collection mark names its object", layer.Object == "log#1" && layer.Ring is null && dropped.Count == 0);
        layer.Show(soil, null, "second");
        check("A ring on the soil takes the place of the marked object",
            layer.Object is null && layer.Ring == soil && dropped.SequenceEqual(["first"]));
        layer.Clear();
        layer.Clear();
        check("The collection mark leaves only once",
            layer.Object is null && layer.Ring is null && dropped.SequenceEqual(["first", "second"]));
    }
}
