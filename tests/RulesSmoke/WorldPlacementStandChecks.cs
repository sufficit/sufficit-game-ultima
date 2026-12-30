using System.Numerics;
using Ultima.Terrain;

// An object of the map stands, shows and blocks from the engine, without a view.
internal static class WorldPlacementStandChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var shape = new ObstacleShape([a, b, top, b, c, top, c, a, top]);
        WorldPlacedObject At(float x, float y, bool ownHeight) =>
            new("test.pyramid", new(x, y, 0), Quaternion.Identity, Vector3.One, ownHeight, .5, () => shape);
        static double Ground(double x, double z) => 3;

        var garden = new WorldGardenObjects<WorldScatterSet>();
        var player = new PlayerSession();
        garden.Block(player);
        garden.Place("low", At(2, 0, false), Ground);
        check("An object stands on the ground as soon as it is placed",
            Math.Abs(garden.Placed.All["low"].Translation.Y - 2.98f) < .0001f);
        check("Placing an object asks for a new collision", garden.IsStale(player));
        garden.Block(player);
        check("A placed object blocks at once", garden.Obstacles.Count == 1);

        garden.Place("high", At(10, 5, true), Ground);
        check("An object with a height of its own keeps it when placed", garden.Placed.All["high"].Translation.Y == 5);

        garden.Scatters.Collected.Add("placed:taken");
        garden.Place("taken", At(20, 0, false), Ground);
        garden.Block(player);
        check("An object already collected is neither shown nor solid",
            !garden.Placed.All["taken"].Shown && garden.Obstacles.Count == 2);
        check("The engine tells the asset of an object on the map",
            garden.Placed.Asset("low") == "test.pyramid" && garden.Placed.Asset("missing") is null);
    }
}
