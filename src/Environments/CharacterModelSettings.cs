using Ultima.Terrain;

namespace Ultima.Environments;

/// <summary>
/// The body models, by id, one environment gives its characters; what it leaves out stays as it was. Remote players
/// wear the companion's model.
/// </summary>
public sealed record CharacterModelSettings(string? Player = null, string? Guide = null, string? Companion = null)
{
    internal bool IsValid() => new[] { Player, Guide, Companion }.All(id => id is null || (id.Length is >= 1 and <= 64 &&
        id.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '.' or '-' or '_')));

    internal WorldCast Apply(WorldCast cast) => cast with
    {
        PlayerModel = Player ?? cast.PlayerModel, GuideModel = Guide ?? cast.GuideModel,
        CompanionModel = Companion ?? cast.CompanionModel,
    };
}
