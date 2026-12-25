using Ultima.Terrain;

internal static class WorldInteractionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Limb contacts consider characters within 4 m of the player",
            PlayerCharacterSpace.InContactRange(0, 0, 4, 0) && !PlayerCharacterSpace.InContactRange(0, 0, 3, 3));
        check("Talking distance is 3.2 m on the horizontal plane",
            WorldInteraction.Near(0, 0, 3.1, 0) && !WorldInteraction.Near(0, 0, 3.2, 0) && WorldInteraction.Near(1, 1, 3, 2));
        check("The garden rules keep Ultima's distances: 3.2 m to talk, 2 m to a lantern, a 36 m map",
            WorldRules.Current is { TalkRadius: 3.2, LanternReach: 2, LanternReachHeight: 2, MapRange: 36 });
        check("The garden cast keeps Ultima's characters: the guide at (0, -14), the companion around (5, 0)",
            WorldCast.Current is { GuideX: 0, GuideZ: -14, CompanionHomeX: 5, CompanionHomeZ: 0, PlayerModel: "character.villager",
                GuideModel: "character.guardian", CompanionModel: "character.wanderer", PlayerSpeaker: "Você", CompanionSpeaker: "Andarilho" });
        check("The action button inspects a lantern, or an object when no NPC is near, and never while frozen",
            WorldInteraction.Inspects(false, true, true, false) && WorldInteraction.Inspects(false, false, false, true) &&
            !WorldInteraction.Inspects(false, false, true, true) && !WorldInteraction.Inspects(true, true, false, true));
        check("Collection refuses out of reach first, then resources already collected",
            WorldInteraction.CollectionRefusal(false, true) == WorldInteraction.TooFar &&
            WorldInteraction.CollectionRefusal(true, true) == WorldInteraction.AlreadyCollected &&
            WorldInteraction.CollectionRefusal(true, false) is null);

        var listening = PlayerFacing.Yaw(0, 0, 0, true, 1, 0, double.NaN, double.NaN, 1, 1d / 60);
        var ignored = PlayerFacing.Yaw(0, 0, 0, false, 1, 0, double.NaN, double.NaN, 1, 1d / 60);
        check("A listening character turns towards its partner; otherwise the partner is ignored",
            listening > 0 && listening < Math.PI / 2 && ignored == 0);
        var still = PlayerFacing.Yaw(0, 0, 0, false, double.NaN, double.NaN, -1, 0, 0, 1d / 60);
        var walking = PlayerFacing.Yaw(0, 0, 0, false, double.NaN, double.NaN, -1, 0, .1, 1d / 60);
        check("A character faces its action point only once it has nearly stopped, and faster than a listener",
            still < 0 && walking == 0 && -still > listening);
    }
}
