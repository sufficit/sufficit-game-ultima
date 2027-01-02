using Ultima.Terrain;

// Which line shows the chosen tunnel points is decided with no scene, page or graphics card.
internal static class WorldTunnelGuideChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldTunnelGuide.Point At(double x, double y, double z) => new(x, y, z);
        static bool Near(WorldTunnelGuide.Point a, WorldTunnelGuide.Point b) =>
            Math.Abs(a.X - b.X) < 1e-9 && Math.Abs(a.Y - b.Y) < 1e-9 && Math.Abs(a.Z - b.Z) < 1e-9;

        check("No tunnel point draws no guide", WorldTunnelGuide.Segments([]).Count == 0);
        var post = WorldTunnelGuide.Segments([At(1, 2, 3)]);
        check("A single tunnel point shows a short post", post.Count == 1 && Near(post[0].From, At(1, 2.2, 3)) && Near(post[0].To, At(1, 2.55, 3)));
        var line = WorldTunnelGuide.Segments([At(0, 0, 0), At(4, 1, 0), At(4, 1, 5)]);
        check("Tunnel points are joined in order above the ground", line.Count == 2 && Near(line[0].From, At(0, .2, 0)) && Near(line[1].To, At(4, 1.2, 5)));
        check("The tunnel guide has no gap", line.Count == 2 && line[0].To == line[1].From);
        var repeated = WorldTunnelGuide.Segments([At(0, 0, 0), At(0, 0, 0), At(2, 0, 0)]);
        check("A repeated tunnel point adds no piece", repeated.Count == 1 && Near(repeated[0].To, At(2, .2, 0)));
        check("The tunnel guide is a thin six-sided line", WorldTunnelGuide.Radius == .03f && WorldTunnelGuide.Sides == 6);
        check("The tunnel guide shines amber", WorldTunnelGuide.Glow is { X: 1, Y: .8f, Z: .33f });
        WorldTunnelGuideLayerChecks.Run(check);
    }
}
