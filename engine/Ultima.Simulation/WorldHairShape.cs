using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Shapes the authored locks of hair in the model's bind space: metres, face toward +Z.</summary>
internal static class WorldHairShape
{
    private static readonly Vector3 Center = new(0, 1.599f, .050f);

    /// <summary>How free a point is, from 0 near the scalp to 1 at the tips, so only the far parts of a lock curl or splay.</summary>
    public static float TipWeight(Vector3 p)
    {
        var v = p - Center;
        var radius = new Vector3(v.X / .075f, v.Y / .087f, v.Z / (v.Z > 0 ? .103f : .084f)).Length();
        return MathF.Max(Smooth(.89f, 1.12f, radius),
            (1 - Smooth(1.555f, 1.61f, p.Y)) * Smooth(.04f, .072f, MathF.Abs(p.X)));
    }

    /// <summary>Where a point of the authored hair goes for one haircut, pattern, oil and dryness.</summary>
    public static Vector3 Move(Vector3 point, WorldCastStyle style)
    {
        var (x, y, z) = (point.X, point.Y, point.Z);
        var crown = Smooth(1.60f, 1.70f, y);
        var fringe = Smooth(.065f, .148f, z) * Smooth(1.54f, 1.61f, y);
        var locks = style.Haircut == "bob" ? (1 - Smooth(1.553f, 1.648f, y)) *
            MathF.Max(Smooth(.04f, .071f, MathF.Abs(x)), 1 - Smooth(.035f, .095f, z)) : 0;
        var (amplitude, frequency, lift, bobLength) = style.HairPattern switch
        {
            "wavy" => (.006f, 90f, .003f, .94f),
            "curly" => (.010f, 145f, .015f, .72f),
            "coily" => (.005f, 235f, .026f, .48f),
            _ => (0f, 0f, 0f, 1f)
        };
        var fitted = point + new Vector3(.004f * crown + .020f * locks * Math.Sign(x),
            -.16f * MathF.Max(0, y - 1.60f) * crown + .004f * fringe - .079f * locks * bobLength,
            -.003f * fringe - .008f * locks);
        var direction = point - Center;
        if (direction.LengthSquared() < 1e-10f) return fitted;
        var outward = Vector3.Normalize(direction);
        var across = new Vector3(outward.Z, 0, -outward.X);
        var angle = MathF.Atan2(x, z - Center.Z);
        var tip = TipWeight(point);
        var (wave, crest) = MathF.SinCos(frequency * (1.67f - y) + 5 * angle);
        var volume = lift + amplitude * .50f * crest;
        var splay = style.HairDryness * tip * tip * (.004f + .004f * MathF.Sin(23 * angle + y * 151));
        return fitted + outward * (tip * volume * (1 - .33f * style.HairOil) + splay - .003f * style.HairOil * tip)
                      + across * (tip * amplitude * wave);
    }

    /// <summary>The brightness of one point: oil darkens the roots and dryness pales the tips.</summary>
    public static float Tone(Vector3 point, WorldCastStyle style)
    {
        var tip = TipWeight(point);
        return 1 - .20f * style.HairOil * (1 - tip) + .09f * style.HairDryness * tip * tip;
    }

    private static float Smooth(float from, float to, float value) => WorldShrubTouch.Smooth(from, to, value);
}
