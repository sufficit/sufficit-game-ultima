using Ultima.Terrain;

internal static class WorldTunnelGuideLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var drawn = new List<string>();
        var dropped = new List<string>();
        var layer = new WorldTunnelGuideLayer<string>(
            segment =>
            {
                var name = $"{segment.From.X:0}-{segment.To.X:0}";
                drawn.Add(name);
                return name;
            },
            dropped.Add);
        void Show(params double[] places)
        {
            drawn.Clear();
            dropped.Clear();
            layer.Show([.. places.Select(x => new WorldTunnelGuide.Point(x, 0, 0))]);
        }

        Show(1);
        check("The first tunnel point draws its post", drawn.SequenceEqual(["1-1"]) && layer.Count == 1);
        Show(1, 4);
        check("The second tunnel point puts a line in place of the post",
            drawn.SequenceEqual(["1-4"]) && dropped.SequenceEqual(["1-1"]) && layer.Count == 1);
        Show(1, 4, 9);
        check("Another tunnel point draws only its own piece", drawn.SequenceEqual(["4-9"]) && dropped.Count == 0 && layer.Count == 2);
        drawn.Clear();
        layer.Clear();
        check("The tunnel line leaves whole", drawn.Count == 0 && dropped.SequenceEqual(["1-4", "4-9"]) && layer.Count == 0);
    }
}
