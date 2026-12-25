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
            garden.Scenery with { Standard = ["chair.office"], Instances = new() { ["chair.office"] = [4, 1, 1, 2, .1, 0, 1] } },
            garden.Mechanics with { Carry = false });
        try
        {
            WorldContent.Use(office);
            check("Another game's items, rules, characters and scenery reach the engine's rules",
                WorldResourceLabels.Label("chair.office") == "Chair" && WorldAssetPhysics.Kind("rock.boulder2") == 0 &&
                !WorldInteraction.Near(0, 0, 2, 0) && WorldHud.MarkerRange == 12 && WorldCast.Current.GuideX == 7 &&
                WorldSceneryPlan.Standard is ["chair.office"] && WorldSceneryPlan.Settings("chair.office")[0] == 4 &&
                WorldSceneryPlan.Settings("scenery.bush").Length == 0 &&
                WorldMechanics.Current is { Carry: false, Guide: true, Companion: true });
            WorldContent.Use(WorldRoomContent.Create());
            check("A room turns the garden's own mechanics off and keeps what both share",
                WorldMechanics.Current is { Carry: false, Guide: false, Companion: false } &&
                WorldCast.Current == garden.Cast && WorldRules.Current == garden.Rules);
        }
        finally { WorldContent.Use(garden); }
        check("The garden's content returns unchanged",
            WorldAssetPhysics.Kind("rock.boulder2") == 1 && WorldInteraction.Near(0, 0, 2, 0) && WorldHud.MarkerRange == 36 &&
            WorldSceneryPlan.Settings("scenery.bush")[0] == 120 &&
            WorldMechanics.Current is { Carry: true, Guide: true, Companion: true });
    }
}
