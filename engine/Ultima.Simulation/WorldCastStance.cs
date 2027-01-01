namespace Ultima.Terrain;

/// <summary>
/// How a scene character stands in its own place, so its state reads from the body and not only from the coloured dot.
/// Angles are radians added to the idle pose: a positive torso or head pitch leans forward, a negative arm pitch
/// raises the arm forward, <c>Open</c> moves an arm away from the body and <c>Turn</c> brings a forearm inwards.
/// </summary>
internal readonly record struct WorldCastStance(string Name, double Torso, double Head,
    WorldCastStance.Arm Left, WorldCastStance.Arm Right)
{
    internal readonly record struct Arm(double Pitch, double Open, double Elbow, double Turn);

    /// <summary>The joint angles of a body in a stance. Arms are mirrored here: a view applies them as they are.</summary>
    internal readonly record struct Joints(double Torso, double Head, Arm Left, Arm Right);

    /// <summary>How far an idle arm hangs away from the body, in radians.</summary>
    internal const double ArmRest = .055;

    private static readonly Arm Folded = new(-.4, 0, -1.35, .95), OnHip = new(.25, .6, -1.1, 1.3), Limp = new(-.2, 0, -.1, 0);

    /// <summary>
    /// The stance of a state: a raised hand waits for a decision, folded arms wait in a queue, hands on the hips are
    /// paused, a slumped body failed, and whoever is away has its back to the desk. Other states keep the idle pose.
    /// </summary>
    internal static WorldCastStance For(string? state) => state switch
    {
        "waiting" => new("raised-hand", 0, -.08, default, new(-2.7, .1, -.35, 0)),
        "queued" => new("folded-arms", 0, 0, Folded, Folded),
        "paused" => new("hands-on-hips", -.03, 0, OnHip, OnHip),
        "failed" => new("slumped", .24, .42, Limp, Limp),
        "away" => new("facing-out", 0, 0, default, default),
        _ => new("idle", 0, 0, default, default),
    };

    /// <summary>
    /// Adds the stance to the pitches of the idle pose, so breathing goes on. <paramref name="weight"/> goes from 0,
    /// the idle pose, to 1, the whole stance.
    /// </summary>
    internal Joints Over(double torso, double head, double left, double right, double weight) =>
        new(torso + Torso * weight, head + Head * weight, Bend(Left, left, 1, weight), Bend(Right, right, -1, weight));

    private static Arm Bend(in Arm arm, double pitch, int side, double weight) =>
        new(pitch + arm.Pitch * weight, -side * (ArmRest + arm.Open * weight), arm.Elbow * weight, side * arm.Turn * weight);
}
