namespace Ultima.Terrain;

internal sealed partial class PlayerAuthoredLayers
{
    // Fraction of the get-up used to hand back to the gait at the end.
    private const double GetUpFade = .08;

    // Writes the get-up layer into the frame. Returns its weight, or 0 when not standing up.
    // The clip's pelvis travels 0.15 m toward the feet; that travel is removed so the body
    // starts over the lying pelvis and ends over the actor without a jump.
    private double SampleGetUp(double progress, Span<double> frame)
    {
        if (progress < 0) return 0;
        var clip = PlayerAuthoredPoses.LayToIdle;
        PlayerAuthoredPoses.Sample(clip, progress * clip.Duration, frame, loop: false);
        Span<double> first = stackalloc double[PlayerAuthoredPoses.Stride];
        Span<double> last = stackalloc double[PlayerAuthoredPoses.Stride];
        PlayerAuthoredPoses.Sample(clip, 0, first, loop: false);
        PlayerAuthoredPoses.Sample(clip, clip.Duration, last, loop: false);
        // The same two axes as before, without an array for each frame of the get-up.
        for (var axis = 3; axis >= 1; axis -= 2)
        {
            var i = PlayerAuthoredPoses.Stride - axis;
            frame[i] -= first[i] + (last[i] - first[i]) * progress;
        }
        return Math.Clamp((1 - progress) / GetUpFade, 0, 1);
    }
}
