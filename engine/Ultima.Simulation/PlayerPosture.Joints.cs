namespace Ultima.Terrain;

// Joint targets for the procedural rig, written after the posture channels. Angles are radians
// about each joint's local X axis. The renderer blends them with the gait pose it already applied:
//   upper += [JointsStart]
//   shoulder += (proneShoulder - shoulder) * prone; elbow += (proneElbow - elbow) * prone
//   shoulder += (sitShoulder - shoulder) * sit + arms; elbow -= armElbow
//   when legs > 0: hip = hip * (1 - legs) + hipTarget; knee = knee * (1 - legs) + kneeTarget
internal sealed partial class PlayerPosture
{
    internal const int JointsStart = 11;
    // Upper-body pitch, then the prone, sit, arm-swing and leg weights.
    private const int JointGlobals = 5;
    // Per side (left, right): prone shoulder, prone elbow, sit shoulder, arm elbow, hip, knee.
    private const int JointsPerSide = 6;
    internal const int JointCount = JointGlobals + 2 * JointsPerSide;

    private void WriteJoints(Span<double> pose)
    {
        var crouch = pose[2];
        var (prone, sit, stride, tuck, crawl, arms) = (pose[3], pose[4], pose[5], pose[6], pose[7], pose[10]);
        var joints = pose.Slice(JointsStart, JointCount);
        joints[0] = crouch * .65 + sit * .16;
        joints[1] = prone;
        joints[2] = sit;
        joints[3] = arms * (1 - .8 * RunningStride);
        tuck *= 1 - .75 * RunningStride;
        // The stride cycle fades out early in the air so the legs do not walk in flight.
        joints[4] = prone > 0 || sit > 0 || tuck > 0 ? Math.Min(1, prone + sit + 2 * tuck) : 0;
        for (var side = 0; side < 2; side++)
        {
            var sign = side == 0 ? 1 : -1;
            var o = JointGlobals + side * JointsPerSide;
            joints[o] = -.12 - 2.16 * crawl + stride * sign * .92;
            joints[o + 1] = -.1 - crawl * .38;
            // Reach forward from the knees, or brace behind the hips when reclining.
            joints[o + 2] = -.32 - 1.20 * _frontBrace + .95 * _backBrace;
            joints[o + 3] = Math.Abs(arms) * .45;
            joints[o + 4] = -1.42 * sit + stride * sign * .42 - .62 * tuck;
            joints[o + 5] = 2.42 * sit + prone * (.08 + Math.Max(0, stride * -sign) * .42) + 1.15 * tuck;
        }
    }
}
