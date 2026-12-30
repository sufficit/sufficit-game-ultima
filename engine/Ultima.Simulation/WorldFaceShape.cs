using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Moves the points of a face to match an actor's style, in the avatar file's bind space (metres, face toward +Z),
/// and says how the features drawn on a simple face look.
/// </summary>
internal static class WorldFaceShape
{
    /// <summary>How rough the ink of a drawn face is, from 0 (mirror) to 1.</summary>
    internal const float InkRoughness = .9f;

    /// <summary>The colour of the ink, and the little it gives off so the face still reads in the dark.</summary>
    internal static Vector3 Ink { get; } = new(.10f, .045f, .028f);

    internal static Vector3 InkGlow { get; } = new(.035f, .014f, .009f);

    /// <summary>Shapes the skin with soft masks that leave the neck and the surrounding face fixed.</summary>
    internal static Vector3 Move(Vector3 point, WorldCastStyle style)
    {
        if (point.Z < .024f || point.Y < 1.45f || point.Y > 1.58f) return point;
        var jaw = Falloff((point.Y - 1.493f) / .04f) * Math.Clamp((point.Z - .024f) / .070f, 0, 1);
        var nose = point.Z > .12f ? Falloff(point.X / .019f, (point.Y - 1.54f) / .018f) : 0;
        var lips = point.Z > .12f ? Falloff(point.X / .031f, (point.Y - 1.508f) / .015f) : 0;
        var nostrils = point.Z > .12f ? Falloff(point.X / .019f, (point.Y - 1.541f) / .015f) : 0;
        return point + new Vector3(point.X * (.18f * style.Jaw * jaw + .22f * style.NoseWidth * nostrils), (point.Y - 1.508f) * .18f * style.Lips * lips,
            .006f * style.Nose * nose + .004f * style.Lips * lips);
    }

    /// <summary>
    /// The eyes, brows and lashes are separate meshes: they move whole, and the lashes grow away from the lid.
    /// Null when the material is none of them or the style leaves it as authored.
    /// </summary>
    internal static Converter<Vector3, Vector3>? Accent(string? material, WorldCastStyle style) => material switch
    {
        "avatar-eyes" when style.Eyes != 0 => point => point with { Z = point.Z + .0018f * style.Eyes },
        "avatar-brows" when style.Brows != 0 => point => point with { Y = point.Y + .003f * style.Brows },
        "avatar-lashes" when style.Lashes != 0 => point => point + style.Lashes * new Vector3(0, (point.Y - 1.574f) * .12f, (point.Z - .128f) * .15f),
        _ => null,
    };

    private static float Falloff(float x, float y = 0)
    {
        var value = Math.Max(0, 1 - x * x - y * y);
        return value * value;
    }
}
