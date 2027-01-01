using System.Numerics;
using Ultima.Terrain;

// Where a placed koi swims is decided with no scene, page or graphics card.
internal static class WorldKoiSwimChecks
{
    internal static void Run(Action<string, bool> check)
    {
        bool circle = true, depth = true, ahead = true;
        for (var time = 0; time < 60_000; time += 250)
        {
            var swim = WorldKoiSwim.At(3, -2, time);
            var next = WorldKoiSwim.At(3, -2, time + 1);
            circle &= Math.Abs(double.Hypot(swim.X, swim.Z) - WorldKoiSwim.Circle) < 1e-9;
            depth &= Math.Abs(swim.Y) <= WorldKoiSwim.Rise;
            double east = next.X - swim.X, north = next.Z - swim.Z;
            // At turn zero the fish faces -X.
            ahead &= (-Math.Cos(swim.Turn) * east + Math.Sin(swim.Turn) * north) / double.Hypot(east, north) > .99;
        }
        check("A koi keeps to its circle around the home", circle);
        check("A koi rises and sinks only a little", depth);
        check("A koi faces the way it swims", ahead);

        check("The same home and time give the same place", WorldKoiSwim.At(3, -2, 5000) == WorldKoiSwim.At(3, -2, 5000));
        var (one, other) = (WorldKoiSwim.At(0, 0, 0), WorldKoiSwim.At(1, 0, 0));
        check("Two homes do not swim as one", double.Hypot(one.X - other.X, one.Z - other.Z) > .1);
        check("At time zero the home at the origin starts east", Math.Abs(one.X - WorldKoiSwim.Circle) < 1e-9 && Math.Abs(one.Z) < 1e-9);

        WorldPlacedObject Placed(string asset) => new(asset, new(3, 1, 2), Quaternion.Identity, Vector3.One, false, .1, () => null);
        var koi = Placed(WorldKoiSwim.Asset);
        var offset = WorldKoiSwim.At(3, -2, 5000);
        var expected = new Vector3(3, 1, 2) + new Vector3((float)offset.X, (float)offset.Y, (float)-offset.Z);
        check("A placed koi swims around its own place", WorldKoiSwim.Place(koi, 5000) is { } swum &&
            Vector3.Distance(swum.Translation, expected) < 1e-5f);
        check("Other placed objects do not swim", WorldKoiSwim.Place(Placed("test.stone"), 5000) is null);
        var before = WorldKoiSwim.Place(koi, 5000)!.Value.Translation.Y;
        koi.Ground((_, _) => 4);
        check("A koi follows the ground when it is reshaped",
            Math.Abs(WorldKoiSwim.Place(koi, 5000)!.Value.Translation.Y - before - 2.98) < 1e-4);
    }
}
