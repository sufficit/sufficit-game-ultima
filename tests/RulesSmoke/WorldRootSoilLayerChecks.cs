using System.Numerics;
using Ultima.Terrain;

// The engine keeps the earth of uprooted plants drawn with no scene, page or graphics card.
internal static class WorldRootSoilLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const double day = 86400000;
        var drawn = 0;
        var bare = new Dictionary<string, float>();
        var places = new Dictionary<string, (Vector3 Centre, bool Shown)>();
        var dropped = new List<string>();
        var layer = new WorldRootSoilLayer<string>(_ => "hollow" + ++drawn, _ => "clod" + ++drawn,
            (soil, radius) => bare[soil] = radius, (clod, centre, shown) => places[clod] = (centre, shown), dropped.Add);

        layer.Hollows.Uproot("shrub:1", 1, 2, 3, 0, .08, 0);
        layer.Open("shrub:1", 0);
        check("The soil a plant left is drawn fully bare", layer.DrawnHollows["shrub:1"] == "hollow1" && Math.Abs(bare["hollow1"] - .1f) < 1e-6f);
        layer.Regrow(26 * day);
        check("The drawn soil shrinks as the grass takes it back", bare["hollow1"] is > .049f and < .051f && drawn == 1);
        layer.Regrow(65 * day);
        check("Soil the grass closed is hidden, not redrawn", bare["hollow1"] == 0 && drawn == 1 && dropped.Count == 0);

        var later = new WorldRelocation("shrub:1", 0, 0, 0, 0, new(4, 5, 6, .2, 70 * day));
        layer.Record(later, 70 * day);
        check("Another uprooting replaces the drawn soil", dropped.SequenceEqual(["hollow1"]) && layer.DrawnHollows["shrub:1"] == "hollow2");
        layer.Record(later, 70 * day);
        check("The same record draws nothing again", drawn == 2);

        var plants = new WorldScatterSet("shrub:", "plant.shrub", [new(1, 2, 3), new(4, 5, 6)], [], []);
        var plant = new WorldCarryItem<WorldScatterSet>(plants, 1, 2, .3, .3, .6, -.5, .3, (.08, .2), 1);
        layer.Follow(plant);
        check("A plant still in the ground gets no clod", layer.DrawnClods.Count == 0);
        plants.Place(1, new(7, 8, 9), Quaternion.Identity, true);
        layer.Follow(plant);
        plants.Place(1, new(8, 8, 9), Quaternion.Identity, true);
        layer.Follow(plant);
        check("A clod is drawn once and follows its plant", drawn == 3 && layer.DrawnClods.Count == 1 &&
            places["clod3"] is { Shown: true } at && Vector3.Distance(at.Centre, new(8, 7.41f, -9)) < 1e-5f);

        layer.Close(plant.Id);
        check("A replanted plant leaves neither soil nor clod drawn", layer.DrawnHollows.Count == 0 && layer.DrawnClods.Count == 0 &&
            dropped.SequenceEqual(["hollow1", "hollow2", "clod3"]));
    }
}
