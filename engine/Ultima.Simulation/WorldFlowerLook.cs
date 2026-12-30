using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How a flower shed by a tree looks, whatever draws it: five petals around a slightly deeper centre.</summary>
internal static class WorldFlowerLook
{
    /// <summary>From the centre to the tip of a petal, in metres.</summary>
    internal const float Radius = .085f;

    /// <summary>How far above its place a flower is drawn, so it does not sink into the ground, in metres.</summary>
    internal const float Lift = .02f;

    /// <summary>How far flowers are drawn, over how much of that they fade and how far they cast a shadow, in metres.</summary>
    internal const float DrawDistance = 60, FadeDistance = 10, ShadowDistance = 12;

    /// <summary>How rough the petals are, from 0 (mirror) to 1.</summary>
    internal const float Roughness = .8f;

    /// <summary>Points around the rim: the tip of each petal and the notch after it.</summary>
    internal const int Rim = 10;

    /// <summary>The tint of the centre, over the colour of the flower.</summary>
    internal static Vector4 CentreTint { get; } = new(.72f, .5f, .45f, 1);

    /// <summary>Where a point of the rim is, from the centre of the flower, and its tint over the colour of the flower.</summary>
    internal static (Vector3 Place, Vector4 Tint) RimPoint(int index)
    {
        var (sin, cos) = MathF.SinCos(MathF.Tau * index / Rim);
        var tip = index % 2 == 0;
        var reach = Radius * (tip ? 1 : .55f);
        return (new(cos * reach, Radius * (tip ? .3f : .16f), sin * reach), tip ? Vector4.One : new(.88f, .85f, .85f, 1));
    }
}
