using System.Numerics;
using Ultima.Terrain;

internal static class WorldPlacedObjectsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A pyramid one metre high; an asset outside the catalog blocks because someone planted it.
        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var reads = 0;
        ObstacleShape Read()
        {
            reads++;
            return new([a, b, top, b, c, top, c, a, top]);
        }
        WorldPlacedObject At(float x, float y, bool ownHeight) =>
            new("test.pyramid", new(x, y, 0), Quaternion.Identity, Vector3.One, ownHeight, .5, Read);
        var placed = new WorldPlacedObjects();
        placed.Set("low", At(2, 0, false));
        placed.Set("high", At(10, 5, true));
        var obstacles = new PlayerObstacles();
        int Blocking()
        {
            obstacles.Clear();
            placed.AddTo(obstacles);
            return obstacles.Count;
        }
        check("Placed objects block the player without a renderer", Blocking() == 2);
        Blocking();
        check("The shape of a placed object is read once", reads == 2);
        placed.Refresh(new HashSet<string> { "placed:low" });
        check("A collected placement stops blocking", Blocking() == 1 && !placed.All["low"].Shown && placed.All["high"].Shown);
        // A slope rising along x: the lowest ground under the foot is half a metre before the centre.
        static double Slope(double x, double z) => x;
        check("A placement rests on the lowest ground under its foot",
            placed.All["low"].Ground(Slope) && Math.Abs(placed.All["low"].Translation.Y - 1.48f) < .0001f);
        check("A placement already on the ground does not move again", !placed.All["low"].Ground(Slope));
        check("A placement with a height of its own ignores the ground",
            !placed.All["high"].Ground(Slope) && placed.All["high"].Translation.Y == 5);
    }
}
