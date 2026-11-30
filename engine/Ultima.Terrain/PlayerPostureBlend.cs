namespace Ultima.Terrain;

/// <summary>
/// Blends the posture joint targets (channel 11 of the posture frame, written by <see cref="PlayerPosture"/>) into the
/// joint angles of the procedural rig. Input and output angles are radians in the order: upper-body pitch, then per
/// side shoulder pitch, elbow pitch, hip pitch and knee pitch. Output index 9 is 1 when the legs were blended.
/// </summary>
internal static class PlayerPostureBlend
{
    internal const int Channel = 11, AngleCount = 9, OutputSize = 10;

    internal static void Apply(ReadOnlySpan<double> pose, ReadOnlySpan<double> current, Span<double> output)
    {
        double prone = pose[Channel + 1], sit = pose[Channel + 2], arms = pose[Channel + 3], legs = pose[Channel + 4];
        output[0] = current[0] + pose[Channel];
        for (var side = 0; side < 2; side++)
        {
            var b = Channel + 5 + side * 6;
            var j = 1 + side * 4;
            double shoulder = current[j], elbow = current[j + 1];
            shoulder += (pose[b] - shoulder) * prone;
            elbow += (pose[b + 1] - elbow) * prone;
            shoulder += (pose[b + 2] - shoulder) * sit + arms;
            elbow -= pose[b + 3];
            output[j] = shoulder;
            output[j + 1] = elbow;
            output[j + 2] = legs > 0 ? current[j + 2] * (1 - legs) + pose[b + 4] : current[j + 2];
            output[j + 3] = legs > 0 ? current[j + 3] * (1 - legs) + pose[b + 5] : current[j + 3];
        }
        output[AngleCount] = legs > 0 ? 1 : 0;
    }
}
