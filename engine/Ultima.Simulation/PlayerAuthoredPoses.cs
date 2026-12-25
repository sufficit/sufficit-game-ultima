namespace Ultima.Terrain;

/// <summary>
/// Authored clips exported by <c>tools/Ultima.Tools export-poses</c>. Each frame holds an
/// actor-space rotation delta per joint, relative to the source rest pose, followed by the
/// pelvis translation delta. Actor space follows Babylon's import: +X right, +Y up, +Z forward.
/// The renderer applies a delta after the skin's bind rotation, so rigs with different bind
/// orientations share the data.
/// </summary>
internal static partial class PlayerAuthoredPoses
{
    internal static readonly string[] Joints =
    [
        "pelvis", "spine_01", "spine_03", "head",
        "clavicle_l", "upperarm_l", "lowerarm_l", "hand_l", "thigh_l", "calf_l", "foot_l",
        "clavicle_r", "upperarm_r", "lowerarm_r", "hand_r", "thigh_r", "calf_r", "foot_r"
    ];
    internal const int Stride = 18 * 4 + 3;
    private const double QuaternionScale = 32767, MillimetresPerMetre = 1000;

    /// <summary>Scales the rotation of one joint toward the rest pose. 0 is rest and 1 keeps the clip.</summary>
    internal static void Soften(Span<double> frame, int joint, double amount)
    {
        var o = joint * 4;
        double length = 0;
        for (var c = 0; c < 4; c++)
        {
            frame[o + c] = (c == 3 ? 1 : 0) + (frame[o + c] - (c == 3 ? 1 : 0)) * amount;
            length += frame[o + c] * frame[o + c];
        }
        length = Math.Sqrt(length);
        for (var c = 0; c < 4; c++) frame[o + c] /= length;
    }

    /// <summary>Blends <paramref name="target"/> into <paramref name="frame"/> by <paramref name="amount"/>.</summary>
    internal static void Blend(Span<double> frame, ReadOnlySpan<double> target, double amount)
    {
        for (var joint = 0; joint < Joints.Length; joint++)
        {
            var o = joint * 4;
            var sign = frame[o] * target[o] + frame[o + 1] * target[o + 1] + frame[o + 2] * target[o + 2] +
                frame[o + 3] * target[o + 3] < 0 ? -1 : 1;
            double length = 0;
            for (var c = 0; c < 4; c++)
            {
                frame[o + c] += (sign * target[o + c] - frame[o + c]) * amount;
                length += frame[o + c] * frame[o + c];
            }
            length = Math.Sqrt(length);
            for (var c = 0; c < 4; c++) frame[o + c] = length > 0 ? frame[o + c] / length : c == 3 ? 1 : 0;
        }
        for (var c = Stride - 3; c < Stride; c++) frame[c] += (target[c] - frame[c]) * amount;
    }

    /// <summary>
    /// Samples a clip at <paramref name="time"/> seconds into <paramref name="output"/>. A looping clip wraps
    /// to its first frame. Otherwise the time is held between the first and the last frame.
    /// </summary>
    internal static void Sample(Clip clip, double time, Span<double> output, bool loop = true)
    {
        var frames = clip.Frames;
        var position = loop ? time * clip.Rate % frames : Math.Clamp(time * clip.Rate, 0, frames - 1);
        if (position < 0) position += frames;
        var first = Math.Min((int)position, frames - 1);
        var second = loop ? (first + 1) % frames : Math.Min(first + 1, frames - 1);
        var t = position - first;
        var a = clip.Keys.AsSpan(first * Stride, Stride);
        var b = clip.Keys.AsSpan(second * Stride, Stride);
        for (var joint = 0; joint < Joints.Length; joint++)
        {
            var offset = joint * 4;
            // Keep both keys in the same hemisphere, then normalise the linear blend.
            var sign = a[offset] * b[offset] + a[offset + 1] * b[offset + 1] + a[offset + 2] * b[offset + 2] +
                a[offset + 3] * b[offset + 3] < 0 ? -1 : 1;
            double length = 0;
            for (var c = 0; c < 4; c++)
            {
                var value = a[offset + c] + (sign * b[offset + c] - a[offset + c]) * t;
                output[offset + c] = value;
                length += value * value;
            }
            length = Math.Sqrt(length);
            for (var c = 0; c < 4; c++) output[offset + c] = length > 0 ? output[offset + c] / length : c == 3 ? 1 : 0;
        }
        for (var c = Stride - 3; c < Stride; c++)
            output[c] = (a[c] + (b[c] - a[c]) * t) / MillimetresPerMetre;
    }
}
