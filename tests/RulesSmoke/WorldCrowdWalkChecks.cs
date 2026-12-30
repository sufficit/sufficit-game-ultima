using System.Numerics;
using Ultima.Models.Core;
using Ultima.Terrain;

// How a crowd's limbs swing is read from the baked walk with no scene, page or graphics card.
internal static class WorldCrowdWalkChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const double hip = .8, shoulder = 1.3;
        var walk = SkeletalClip.BakeWalk(hip, shoulder);
        var times = WorldCrowdWalk.Times(walk);
        check("The crowd's walk closes on its first frame", times.Length == walk.Frames + 1 && times[0] == 0 &&
            Math.Abs(times[^1] - (float)walk.Frames / walk.Fps) < 1e-6f);

        var body = WorldCrowdWalk.Limb(walk, 0);
        check("The body of a crowd walker does not swing", body.Pivot == 0 && body.Turns.All(turn => Near(turn, Quaternion.Identity)));

        var (left, right, arm) = (WorldCrowdWalk.Limb(walk, 1), WorldCrowdWalk.Limb(walk, 2), WorldCrowdWalk.Limb(walk, 3));
        check("Legs turn at the hip and arms at the shoulder", Math.Abs(left.Pivot - hip) < 1e-4 &&
            Math.Abs(right.Pivot - hip) < 1e-4 && Math.Abs(arm.Pivot - shoulder) < 1e-4);
        check("Every limb has a turn for each time", left.Turns.Length == times.Length && arm.Turns.Length == times.Length);
        check("A limb ends its walk where it began", left.Turns[0] == left.Turns[^1] && arm.Turns[0] == arm.Turns[^1]);

        // A quarter of the clip is the widest step.
        var quarter = walk.Frames / 4;
        check("The turn is the baked one, reversed by the mirror",
            Near(left.Turns[quarter], Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.28f)));
        check("The legs of a crowd walker swing against each other",
            Enumerable.Range(0, times.Length).All(i => Near(left.Turns[i], Quaternion.Conjugate(right.Turns[i]))));
    }

    private static bool Near(Quaternion a, Quaternion b) => (a - b).Length() < 1e-5f;
}
