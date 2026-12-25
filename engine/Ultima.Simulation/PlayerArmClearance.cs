using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Keeps the composed skin arms clear of the torso and of each other in actor space, in metres.</summary>
internal static class PlayerArmClearance
{
    internal const int InputLength = 46;
    internal const int OutputLength = 16;
    private const int Choices = 22;

    // A compact representation of the rendered shoulder, elbow, wrist, and palm joints.
    private readonly record struct Arm(Vector3 Shoulder, Vector3 Elbow, Vector3 Wrist, Vector3 Palm)
    {
        internal Arm With(Vector3 elbow, Vector3 wrist) => new(Shoulder, elbow, wrist, Palm + wrist - Wrist);
    }

    private readonly record struct Torso(Vector3 Lower, Vector3 Upper, float Width, float Depth, float Radius);
    private readonly record struct Candidate(Arm Arm, float Cost);

    // Layout: spine low and spine high XYZ; then each arm's four XYZ positions and its upper
    // and lower actor-space quaternions. Output is two upper/lower quaternion pairs, left first.
    // A zero first quaternion denotes an unmodified frame.
    internal static void Correct(ReadOnlySpan<double> input, Span<double> result)
    {
        result.Clear();
        if (input.Length < InputLength) return;
        var left = ReadArm(input[6..]);
        var right = ReadArm(input[26..]);
        var width = Vector3.Distance(left.Shoulder, right.Shoulder);
        if (width < .1f) return;
        var chest = (left.Shoulder + right.Shoulder) * .5f;
        var lower = ReadPosition(input);
        var high = ReadPosition(input[3..]);
        // The middle spine joint sits behind the belly. The upper torso follows the shoulders
        // as the player leans. Its horizontal cross section is an ellipse padded for the arms.
        var torso = new Torso(
            new Vector3(lower.X, lower.Y - width * .27f, lower.Z),
            new Vector3(chest.X, chest.Y + width * .07f, high.Z * .25f + chest.Z * .75f),
            width * .44f, width * .30f, width * .10f);
        var leftContact = TorsoContact(left, torso);
        var rightContact = TorsoContact(right, torso);
        var armsContact = ArmsContact(left, right, torso.Radius);
        if (Math.Max(Math.Max(leftContact, rightContact), armsContact) <= .001f) return;

        Span<Candidate> leftOptions = stackalloc Candidate[Choices];
        Span<Candidate> rightOptions = stackalloc Candidate[Choices];
        FindChoices(left, torso, -1, leftOptions);
        FindChoices(right, torso, 1, rightOptions);
        var bestLeft = left;
        var bestRight = right;
        var best = 12 * (leftContact + rightContact + armsContact);
        foreach (var l in leftOptions)
        foreach (var r in rightOptions)
        {
            if (l.Cost + r.Cost >= best) continue;
            var score = l.Cost + r.Cost + 12 * ArmsContact(l.Arm, r.Arm, torso.Radius);
            if (!(score < best)) continue;
            best = score;
            bestLeft = l.Arm;
            bestRight = r.Arm;
        }
        if (bestLeft == left && bestRight == right) return;
        WriteArm(result, input[18..], left, bestLeft);
        WriteArm(result[8..], input[38..], right, bestRight);
    }

    private static void FindChoices(Arm arm, Torso torso, int side, Span<Candidate> choices)
    {
        choices.Fill(new Candidate(arm, float.PositiveInfinity));
        AddChoice(choices, new(arm, 12 * TorsoContact(arm, torso)));
        var upper = Vector3.Distance(arm.Shoulder, arm.Elbow);
        var lower = Vector3.Distance(arm.Elbow, arm.Wrist);
        if (upper < .01f || lower < .01f) return;

        // Try several wrist targets and elbow poles on the exact two-bone circle. Outward
        // poles let the elbows remain outside the chest even when the wrists need to cross.
        ReadOnlySpan<float> turns = [0, .48f, -.48f, 1.05f, -1.05f, 1.7f, -1.7f];
        for (var front = 0; front <= 6; front++)
        for (var outward = 0; outward <= 2; outward++)
        {
            var goal = arm.Wrist + new Vector3(side * .045f * outward, 0, .06f * front);
            var reach = goal - arm.Shoulder;
            var distance = reach.Length();
            if (distance < .001f) continue;
            var axis = reach / distance;
            distance = Math.Clamp(distance, Math.Abs(upper - lower) + .001f, upper + lower - .001f);
            var wrist = arm.Shoulder + axis * distance;
            var along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
            var center = arm.Shoulder + axis * along;
            var radius = MathF.Sqrt(Math.Max(0, upper * upper - along * along));
            var pole = arm.Elbow - center;
            pole -= axis * Vector3.Dot(pole, axis);
            if (pole.LengthSquared() < 1e-8f) pole = Vector3.Cross(axis, Vector3.UnitX);
            if (pole.LengthSquared() < 1e-8f) pole = Vector3.Cross(axis, Vector3.UnitY);
            pole = Vector3.Normalize(pole);
            var tangent = Vector3.Cross(axis, pole);
            // Keep the best elbow for each wrist target so the pair search can choose
            // distinct depths even when many elbow angles favor the original wrist.
            var goalBest = new Candidate(arm, float.PositiveInfinity);
            foreach (var angle in turns)
            {
                var (sin, cos) = MathF.SinCos(angle);
                var elbow = center + radius * (pole * cos + tangent * sin);
                var candidate = arm.With(elbow, wrist);
                var deviation = .30f * Vector3.Distance(elbow, arm.Elbow) + .45f * Vector3.Distance(wrist, arm.Wrist);
                var cost = deviation + 12 * TorsoContact(candidate, torso);
                if (cost < goalBest.Cost) goalBest = new(candidate, cost);
            }
            AddChoice(choices, goalBest);
        }
    }

    private static void AddChoice(Span<Candidate> choices, Candidate candidate)
    {
        if (candidate.Cost >= choices[^1].Cost) return;
        var i = choices.Length - 1;
        while (i > 0 && candidate.Cost < choices[i - 1].Cost)
        {
            choices[i] = choices[i - 1];
            i--;
        }
        choices[i] = candidate;
    }

    private static Arm ReadArm(ReadOnlySpan<double> data) =>
        new(ReadPosition(data), ReadPosition(data[3..]), ReadPosition(data[6..]), ReadPosition(data[9..]));

    private static Vector3 ReadPosition(ReadOnlySpan<double> v) => new((float)v[0], (float)v[1], (float)v[2]);

    private static void WriteArm(Span<double> result, ReadOnlySpan<double> source, Arm from, Arm to)
    {
        WriteRotation(result, source, from.Elbow - from.Shoulder, to.Elbow - to.Shoulder);
        WriteRotation(result[4..], source[4..], from.Wrist - from.Elbow, to.Wrist - to.Elbow);
    }

    private static void WriteRotation(Span<double> result, ReadOnlySpan<double> source, Vector3 from, Vector3 to)
    {
        var a = Vector3.Normalize(from);
        var b = Vector3.Normalize(to);
        var dot = Vector3.Dot(a, b);
        var cross = Vector3.Cross(a, b);
        var delta = dot < -.9999f
            ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(a, Math.Abs(a.X) < .7f ? Vector3.UnitX : Vector3.UnitY)), MathF.PI)
            : Quaternion.Normalize(new Quaternion(cross, 1 + dot));
        var current = new Quaternion((float)source[0], (float)source[1], (float)source[2], (float)source[3]);
        var q = Quaternion.Normalize(Quaternion.Concatenate(current, delta));
        (result[0], result[1], result[2], result[3]) = (q.X, q.Y, q.Z, q.W);
    }

    private static float TorsoContact(Arm arm, Torso torso)
    {
        var result = 0f;
        for (var i = 1; i <= 5; i++)
        {
            result = Math.Max(result, PointContact(Vector3.Lerp(arm.Shoulder, arm.Elbow, .24f + i * .152f), torso));
            result = Math.Max(result, PointContact(Vector3.Lerp(arm.Elbow, arm.Wrist, i * .2f), torso, inFront: true));
            result = Math.Max(result, PointContact(Vector3.Lerp(arm.Wrist, arm.Palm, i * .2f), torso, inFront: true));
        }
        return result;
    }

    private static float PointContact(Vector3 p, Torso torso, bool inFront = false)
    {
        if (p.Y < torso.Lower.Y || p.Y > torso.Upper.Y) return 0;
        var center = Vector3.Lerp(torso.Lower, torso.Upper, (p.Y - torso.Lower.Y) / (torso.Upper.Y - torso.Lower.Y));
        var x = (p.X - center.X) / (torso.Width + torso.Radius);
        var z = (p.Z - center.Z) / (torso.Depth + torso.Radius);
        // A reach crossing the chest must leave it on the front side. Taper the
        // constraint toward the sides so hands beside the torso stay free.
        if (inFront && Math.Abs(x) < 1)
            return Math.Max(0, MathF.Sqrt(1 - x * x) - z) * (1 - Math.Abs(x)) * (torso.Depth + torso.Radius);
        return Math.Max(0, 1 - MathF.Sqrt(x * x + z * z)) * (torso.Depth + torso.Radius);
    }

    private static float ArmsContact(Arm left, Arm right, float radius)
    {
        var distance = SegmentDistance(left.Elbow, left.Wrist, right.Elbow, right.Wrist);
        distance = Math.Min(distance, SegmentDistance(left.Elbow, left.Wrist, right.Wrist, right.Palm));
        distance = Math.Min(distance, SegmentDistance(left.Wrist, left.Palm, right.Elbow, right.Wrist));
        distance = Math.Min(distance, SegmentDistance(left.Wrist, left.Palm, right.Wrist, right.Palm));
        return Math.Max(0, 2 * radius - distance);
    }

    private static float SegmentDistance(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        var u = b - a;
        var v = d - c;
        var w = a - c;
        var uu = Vector3.Dot(u, u);
        var vv = Vector3.Dot(v, v);
        if (uu < 1e-8f || vv < 1e-8f) return Vector3.Distance(a, c);
        var uv = Vector3.Dot(u, v);
        var uw = Vector3.Dot(u, w);
        var vw = Vector3.Dot(v, w);
        var denominator = uu * vv - uv * uv;
        var s = denominator > 1e-8f ? Math.Clamp((uv * vw - uw * vv) / denominator, 0, 1) : 0;
        var t = Math.Clamp((uv * s + vw) / vv, 0, 1);
        s = Math.Clamp((uv * t - uw) / uu, 0, 1);
        return (w + s * u - t * v).Length();
    }
}
