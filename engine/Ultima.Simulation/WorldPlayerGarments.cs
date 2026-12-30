using System.Numerics;

namespace Ultima.Terrain;

/// <summary>What the player wears: the garment variant, its hood or scarf, and the complexion nearest the body's tone.</summary>
internal static class WorldPlayerGarments
{
    internal const string Shirt = "shirt", Hoodie = "hoodie", LongSleeve = "long-sleeve";

    /// <summary>Mean colours (sRGB) of the light, medium and dark complexions.</summary>
    internal static readonly int[] Complexions = [0xd99d81, 0xc3937c, 0x60402e];

    /// <summary>The variant a JSON string asks for; anything unknown is the shirt.</summary>
    internal static string Variant(string json) => json.Trim().Trim('"') switch
    {
        Hoodie => Hoodie,
        LongSleeve => LongSleeve,
        _ => Shirt,
    };

    internal static bool HasHood(string variant) => variant == Hoodie;

    /// <summary>Whether the outfit's scarf is worn: the hoodie replaces it.</summary>
    internal static bool HasScarf(string variant, int[] outfit) => outfit[3] != 0 && !HasHood(variant);

    /// <summary>How rough the scarf's cloth is, from 0 (mirror) to 1.</summary>
    internal const float ScarfRoughness = .85f;

    /// <summary>The linear colour of the scarf: the packed shirt colour, lightened to stand apart from it.</summary>
    internal static Vector3 ScarfColour(int shirt) => Vector3.Lerp(WorldColour.Linear(shirt), Vector3.One, .22f);

    /// <summary>
    /// The scale of the scarf's loose end (WorldScarfShape.End): it shortens when the chest is close to the floor, as when lying
    /// down. Heights are in metres; full is the scale of the standing body.
    /// </summary>
    internal static double ScarfLength(double chest, double support, double full) => Math.Clamp((chest - support) / .20, .05, full);

    /// <summary>The forward pitch of the loose end, in radians: it never swings into the chest.</summary>
    internal static double ScarfPitch(double angle) => Math.Max(.06, angle);

    /// <summary>The index of the complexion nearest a skin colour, with channels from 0 to 1.</summary>
    internal static int Complexion(double red, double green, double blue)
    {
        var (nearest, least) = (0, double.PositiveInfinity);
        for (var i = 0; i < Complexions.Length; i++)
        {
            var tone = Complexions[i];
            var (r, g, b) = (((tone >> 16) & 255) / 255.0 - red, ((tone >> 8) & 255) / 255.0 - green, (tone & 255) / 255.0 - blue);
            var distance = r * r + g * g + b * b;
            if (distance < least) (nearest, least) = (i, distance);
        }
        return nearest;
    }
}
