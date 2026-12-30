using Ultima.Terrain;

// Where uprooted plants left bare soil and how the grass closes it are decided with no scene, page or graphics card.
internal static class WorldRootHollowsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const double day = 86400000;
        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;
        static WorldRelocation Moved(string id, WorldRootHollow? hollow) => new(id, 0, 0, 0, 0, hollow);

        var hollows = new WorldRootHollows();
        hollows.Uproot("a", 1.23456, 2, -3.45678, -.5, .08, 5 * day);
        var soil = hollows.All["a"];
        check("The bare soil keeps the plant's place to the millimetre", Near(soil.X, 1.235) && Near(soil.Z, -3.457));
        check("The bare soil lies just above the plant's foot", Near(soil.Y, 1.512));
        check("The bare soil is wider than the root", Near(soil.Radius, .1) && soil.SinceMs == 5 * day);
        check("Fresh soil is fully bare", Near(WorldRootHollows.Bare(soil, 5 * day), .1));
        check("The grass takes the soil back over weeks", WorldRootHollows.Bare(soil, 26 * day) is > .049 and < .051);
        check("In the end the grass closes it", WorldRootHollows.Bare(soil, 65 * day) == 0);

        check("A record without soil opens none", !hollows.Record(Moved("b", null)) && hollows.All.Count == 1);
        check("A record of the same uprooting changes nothing",
            !hollows.Record(Moved("a", new(9, 9, 9, 9, 5 * day))) && hollows.All["a"] == soil);
        var later = new WorldRootHollow(4, 5, 6, .2, 8 * day);
        check("A record of another uprooting replaces the soil", hollows.Record(Moved("a", later)) && hollows.All["a"] == later);
        hollows.Replant("a");
        check("A replanted plant leaves no bare soil", hollows.All.Count == 0);

        check("The clod hangs below the plant's foot by part of the root's depth", Near(WorldRootHollows.ClodHeight(-.5, .2), -.59));
        check("The top of the clod still covers the plant's foot", WorldRootHollows.ClodHeight(0, .2) + .2 > 0);
        check("Turned soil is dark brown and dull",
            WorldRootHollows.Colour is { X: .133f, Y: .060f, Z: .025f } && WorldRootHollows.Roughness == .96f);
        check("The bare soil is a thin patch", WorldRootHollows.HalfThickness == .006f);
    }
}
