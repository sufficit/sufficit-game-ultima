namespace Ultima.Terrain;

/// <summary>Ultima's fixed characters. This file is game content: another game replaces it and keeps the engine.</summary>
internal static class WorldGardenCast
{
    internal static WorldCast Create() => new(PlayerModel: "character.villager", GuideModel: "character.guardian",
        CompanionModel: "character.wanderer", GuideX: 0, GuideZ: -14, CompanionHomeX: 5, CompanionHomeZ: 0,
        PlayerSpeaker: "Você", CompanionSpeaker: "Andarilho");
}
