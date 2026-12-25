using Ultima.Terrain;

/// <summary>One definition per item (WorldItemCatalog) feeds size, weight, name and blocking.</summary>
internal static class WorldItemCatalogChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("One definition gives a boulder its size, weight, name and blocking",
            WorldAssetCanon.Size("rock.boulder2") == 1.9 && WorldAssetPhysics.Kind("rock.boulder2") == 1 &&
            Math.Abs(WorldAssetPhysics.Mass("rock.boulder2", 1, 1, 1) - 1100) < 1e-9 &&
            WorldObstacleRules.Label("rock.boulder2", false) == "Pedra");
        check("Only the pine blocks at its trunk",
            WorldObstacleRules.TrunkScale("flora.pine") == .28 && WorldObstacleRules.TrunkScale("prop.log") == 0);
        check("An item the game does not define stays in place and blocks only when planted",
            WorldAssetPhysics.Kind("prop.unknown") == 0 && WorldAssetPhysics.Mass("prop.unknown", 1, 1, 1) == 0 &&
            WorldObstacleRules.Label("prop.unknown", false) is null &&
            WorldObstacleRules.Label("prop.unknown", true) == WorldObstacleRules.PlantedLabel);
        var other = new WorldItemCatalog(new WorldItem("chair.office") { Name = "Cadeira" });
        check("Another game can bring its own items",
            other.Find("chair.office")?.Name == "Cadeira" && other.Find("flora.pine") is null);
        var refused = false;
        try { _ = new WorldItemCatalog(new WorldItem("a"), new WorldItem("a")); }
        catch (ArgumentException) { refused = true; }
        check("Two items cannot share an id", refused);
    }
}
