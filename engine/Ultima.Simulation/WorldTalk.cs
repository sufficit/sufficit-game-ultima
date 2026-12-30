namespace Ultima.Terrain;

/// <summary>
/// Who the player talks to while a conversation holds it still, where that partner stands and how long a spoken line
/// moves a mouth. A view only draws the characters named here.
/// </summary>
internal sealed class WorldTalk
{
    internal const string Player = "player", Guide = "npc", Companion = "wanderer";

    /// <summary>Guide, Companion, or null without a conversation.</summary>
    internal string? Partner { get; private set; }

    /// <summary>Takes the speaker of an open conversation; any speaker but the companion is the guide.</summary>
    internal void Open(bool frozen, string? speaker) =>
        Partner = !frozen || string.IsNullOrEmpty(speaker) ? null
            : speaker == WorldCast.Current.CompanionSpeaker ? Companion : Guide;

    /// <summary>The character whose mouth a line moves: the player, the partner, or null without either.</summary>
    internal string? Voice(string? speaker) => speaker == WorldCast.Current.PlayerSpeaker ? Player : Partner;

    /// <summary>How long a line of this many characters moves the mouth, in seconds.</summary>
    internal static double Seconds(double length) => Math.Clamp(length * .038, .65, 3.2);

    /// <summary>Where the partner stands, NaN without one.</summary>
    internal (double X, double Z) Place(WorldCompanion companion) => Partner switch
    {
        Guide => (WorldGuide.X, WorldGuide.Z),
        Companion => (companion.X, companion.Z),
        _ => (double.NaN, double.NaN),
    };
}
