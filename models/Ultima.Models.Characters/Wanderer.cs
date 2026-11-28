using Ultima.Models.Core;

namespace Ultima.Models.Characters;

/// <summary>Remote player model with the standard proportions and a purple shirt.</summary>
public sealed class Wanderer : VillagerBase
{
    public override string Id => "character.wanderer";
    public override string Name => "Andarilho (jogador remoto)";
    public override string Category => "character";

    public Wanderer() : base(
        shirt: [0.66, 0.30, 0.82],
        pants: [0.24, 0.18, 0.30],
        skin: [0.88, 0.70, 0.56],
        hair: [0.20, 0.13, 0.08])
    { }
}
