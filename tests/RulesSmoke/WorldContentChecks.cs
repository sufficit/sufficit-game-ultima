using Ultima.Terrain;

/// <summary>Another game replaces the garden's items, rules, characters and scenery in one step.</summary>
internal static class WorldContentChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var garden = WorldContent.Current;
        var office = new WorldContent(
            new WorldItemCatalog(new WorldItem("chair.office") { Name = "Chair" }),
            garden.Rules with { TalkRadius = 1.5, MapRange = 12 },
            garden.Cast with { GuideX = 7 },
            garden.Scenery with { Standard = ["chair.office"], Instances = new() { ["chair.office"] = [4, 1, 1, 2, .1, 0, 1] } });
        try
        {
            WorldContent.Use(office);
            check("Another game's items, rules, characters and scenery reach the engine's rules",
                WorldResourceLabels.Label("chair.office") == "Chair" && WorldAssetPhysics.Kind("rock.boulder2") == 0 &&
                !WorldInteraction.Near(0, 0, 2, 0) && WorldHud.MarkerRange == 12 && WorldCast.Current.GuideX == 7 &&
                WorldSceneryPlan.Standard is ["chair.office"] && WorldSceneryPlan.Settings("chair.office")[0] == 4 &&
                WorldSceneryPlan.Settings("scenery.bush").Length == 0);
        }
        finally { WorldContent.Use(garden); }
        check("The garden's content returns unchanged",
            WorldAssetPhysics.Kind("rock.boulder2") == 1 && WorldInteraction.Near(0, 0, 2, 0) && WorldHud.MarkerRange == 36 &&
            WorldSceneryPlan.Settings("scenery.bush")[0] == 120);
    }
}
