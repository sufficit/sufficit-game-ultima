using System.Numerics;
using Ultima.Terrain;

// Maps replace each other with no scene, page or graphics card.
internal static class WorldPlacementTurnChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var placed = new WorldPlacedObjects();
        var first = placed.Begin();
        check("The first map fills the empty garden", first.Filling && placed.IsCurrent(first));
        placed.Set("one", Placed());

        var second = placed.Begin();
        check("A later map replaces the set, and the older one stops", !second.Filling && placed.IsCurrent(second) && !placed.IsCurrent(first));
        check("The drawn set stays until the replacement is ready", placed.All.ContainsKey("one"));
        placed.Finish(second);
        check("A replacement drops the old set", placed.All.Count == 0);

        var third = placed.Begin();
        placed.Set("two", Placed());
        placed.Finish(third);
        check("Filling keeps what was already placed", third.Filling && placed.All.ContainsKey("two"));

        const string map = """
            [{"uid":"none","asset":"a"},{"uid":"zero","asset":"a","y":0},
             {"uid":"text","asset":"a","y":"3"},{"uid":"high","asset":"a","y":1.5},{"uid":"low","asset":"a","y":-1}]
            """;
        check("Only a height other than zero is an object's own",
            string.Join(',', WorldPlacementRequest.Read(map, 0, 0).Where(request => request.OwnHeight).Select(request => request.Uid)) == "high,low");

        static WorldPlacedObject Placed() => new("test", Vector3.Zero, Quaternion.Identity, Vector3.One, true, 0, () => null);
    }
}
