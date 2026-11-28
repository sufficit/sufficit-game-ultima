using Ultima.Models.Core;

namespace Ultima.Models.Characters;

/// <summary>Local player model with its standard colors and optional body overrides.</summary>
public sealed class Villager : VillagerBase
{
    public override string Id => "character.villager";
    public override string Name => "Aldeão (jogador)";
    public override string Category => "character";

    public Villager() : base(
        shirt: [0.20, 0.50, 0.92],
        pants: [0.20, 0.22, 0.28],
        skin: [0.90, 0.72, 0.58],
        hair: [0.20, 0.13, 0.08])
    { }
}
