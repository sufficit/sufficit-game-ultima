using System.Numerics;
using Ultima.Terrain;

internal static class WorldScatterSetChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A pyramid one metre high; the fixed radius makes one circle per copy.
        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var shape = new ObstacleShape([a, b, top, b, c, top, c, a, top]);
        var set = new WorldScatterSet("log:", "prop.log", [new(0, 0, 0), new(10, 0, 0), new(20, 0, 0)],
            [Quaternion.Identity, Quaternion.Identity, Quaternion.Identity], [Vector3.One, Vector3.One, Vector3.One], shape, .5);
        var obstacles = new PlayerObstacles();
        int Blocking(int carried)
        {
            obstacles.Clear();
            obstacles.Add(set, carried);
            return obstacles.Count;
        }
        check("Every copy in the garden blocks the player without a renderer", Blocking(-1) == 3);
        check("The copy being carried does not block", Blocking(1) == 2);
        set.Refresh((x, _, _, _) => x > 15);
        check("A collected copy stops blocking", Blocking(-1) == 2 && set.Hidden == 1 && !set.IsShown(2));
        var before = obstacles.Colliders;
        set.Relocate("log:0", new(5, 0, 0), Quaternion.Identity);
        check("A copy put down elsewhere blocks at its new place",
            Blocking(-1) == 2 && set.IsMoved(0) && !obstacles.Colliders.SequenceEqual(before));

        var plain = new WorldScatterSet("fern:", "flora.fern", [Vector3.Zero, Vector3.UnitX], [], []);
        check("Copies without rotations or scales stand upright at their own size",
            plain.Rotation(1) == Quaternion.Identity && plain.Scale(1) == Vector3.One);

        var surface = new TerrainSurface(flatHeight: 0);
        var plan = new double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.Fill(plan, "instances", "glb-flora.fern", 40, double.NaN, double.NaN, double.NaN, 1, 1.2, 0);
        var copies = TerrainScatter.All(plan, surface, 0, 0);
        var first = new double[TerrainScatter.Header + TerrainScatter.Batch * TerrainScatter.Channels];
        TerrainScatter.Fill(first, surface, TerrainScatterPlan.SeedOf("glb-flora.fern"), TerrainScatter.Batch, 1600, false, false,
            0, 0, 5, double.PositiveInfinity, .6, 1, 1.2, 0);
        var length = (int)first[2] * TerrainScatter.Channels;
        check("Planting a whole scatter keeps the batch order and stops at the count",
            length > 0 && copies.Length > length && copies.Length <= 40 * TerrainScatter.Channels &&
            copies.AsSpan(0, length).SequenceEqual(first.AsSpan(TerrainScatter.Header, length)));
    }
}
