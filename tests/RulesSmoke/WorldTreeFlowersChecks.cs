using System.Numerics;
using Ultima.Terrain;

// Which trees shed flowers is decided with no scene, page or graphics card.
internal static class WorldTreeFlowersChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldPlacedObject Tree(string asset, float x) => new(asset, new(x, 0, 0), Quaternion.Identity, Vector3.One, true, .5, () => null);
        var placed = new WorldPlacedObjects();
        placed.Set("yellow", Tree("flora.ipe-yellow", 0));
        placed.Set("pine", Tree("tree.pine", 40));
        var trees = new WorldTreeFlowers(new Random(5));
        void Step(double seconds) => trees.Advance(placed, .1, seconds, 0, (_, _) => 0);

        Step(3600);
        check("Only flowering trees shed, over flowers already on the ground", trees.Kinds is [{ Asset: "flora.ipe-yellow" }]
            && trees.Counts == (0, WorldFallingFlowers.CarpetPerTree));
        for (var i = 1; i <= 10; i++) Step(3600 + i * .1);
        check("A flowering tree keeps letting flowers go", trees.Counts.Falling > 0);

        placed.Set("second", Tree("flora.ipe-yellow", 20));
        placed.Set("pink", Tree("flora.ipe-pink", -20));
        Step(3602);
        check("Trees of a kind share their flowers, and a new kind comes last",
            trees.Kinds is [{ Asset: "flora.ipe-yellow" }, { Asset: "flora.ipe-pink" }]
            && trees.Kinds[1].Flowers.Resting == WorldFallingFlowers.CarpetPerTree && trees.Kinds[0].Color != trees.Kinds[1].Color);

        var hidden = new WorldPlacedObjects();
        hidden.Set("gone", Tree("flora.ipe-pink", 0));
        hidden.Refresh(new HashSet<string> { "placed:gone" });
        var none = new WorldTreeFlowers();
        none.Advance(hidden, 5, 3600, 0, (_, _) => 0);
        check("A collected tree sheds nothing", none.Kinds.Count == 0);
    }
}
