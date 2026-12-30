using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How the water and the deposits a dig exposes look, by the kind their record carries. It uses no renderer type.</summary>
internal static class WorldDepositShape
{
    /// <summary>The kinds of record: level groundwater, then stone, iron and copper.</summary>
    internal const int Water = 0, Stone = 1, Iron = 2, Copper = 3, Kinds = 4;

    /// <summary>The red, green, blue and opacity of a kind, from 0 to 1. Only the water lets light through.</summary>
    internal static Vector4 Color(int kind) => kind switch
    {
        Water => new(.11f, .32f, .33f, .65f),
        Stone => new(.45f, .41f, .34f, 1),
        Iron => new(.40f, .22f, .13f, 1),
        Copper => new(.52f, .31f, .18f, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>How rough a kind is, from 0 to 1: the water shines, the deposits do not.</summary>
    internal static float Roughness(int kind) => kind == Water ? .16f : .83f;

    /// <summary>
    /// A deposit is an eight-sided lump around its centre: its long and short half axes on the ground, and how far it
    /// rises above and sinks below. The place turns it, so that neighbours do not line up.
    /// </summary>
    internal static (Vector3 Side, Vector3 Front, float Rise, float Sink) Lump(float turn, float radius)
    {
        var side = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)) * radius * 1.3f;
        return (side, new Vector3(-side.Z, 0, side.X) * .72f, radius * .74f, radius * .6f);
    }
}
