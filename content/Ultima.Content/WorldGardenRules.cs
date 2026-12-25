namespace Ultima.Terrain;

/// <summary>Ultima's distances and texts. This file is game content: another game replaces it and keeps the engine.</summary>
internal static class WorldGardenRules
{
    internal static WorldRules Create() => new(TalkRadius: 3.2, LanternReach: 2, LanternReachHeight: 2, MapRange: 36,
        TooFar: "Aproxime-se para coletar.", AlreadyCollected: "Esse recurso já foi coletado.");
}
