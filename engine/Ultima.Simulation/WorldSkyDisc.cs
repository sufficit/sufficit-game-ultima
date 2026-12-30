using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// How the sun and the moon look in every view: the diameter in metres at <see cref="Distance"/> from the eye, the linear
/// colour of the glow and how strong it is.
/// </summary>
internal readonly record struct WorldSkyDisc(float Diameter, Vector3 Glow, float Strength)
{
    /// <summary>Metres from the eye to the sun and the moon.</summary>
    internal const float Distance = 75;

    private const double Faintest = .05;

    /// <summary>The look of the sun.</summary>
    internal static WorldSkyDisc Sun { get; } = new(.88f, new(1, .82f, .52f), 3);

    /// <summary>The look of the moon.</summary>
    internal static WorldSkyDisc Moon { get; } = new(.96f, new(.88f, .91f, .96f), 3);

    /// <summary>Whether a disc at this level of the lighting frame is bright enough to show.</summary>
    internal static bool Shows(double level) => level > Faintest;
}
