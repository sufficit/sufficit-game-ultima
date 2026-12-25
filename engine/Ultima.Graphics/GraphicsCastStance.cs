namespace Ultima.Terrain.Graphics;

/// <summary>
/// How a scene character stands in its own place, so its state reads from the body and not only from the coloured dot.
/// Angles are radians added to the idle pose: a positive torso or head pitch leans forward, a negative arm pitch
/// raises the arm forward, <c>Open</c> moves an arm away from the body and <c>Turn</c> brings a forearm inwards.
/// </summary>
internal readonly record struct GraphicsCastStance(string Name, double Torso, double Head,
    GraphicsCastStance.Arm Left, GraphicsCastStance.Arm Right, bool FacesOut = false)
{
    internal readonly record struct Arm(double Pitch, double Open, double Elbow, double Turn);

    private static readonly Arm Folded = new(-.4, 0, -1.35, .95), OnHip = new(.25, .6, -1.1, 1.3), Limp = new(-.2, 0, -.1, 0);

    /// <summary>
    /// The stance of a state: a raised hand waits for a decision, folded arms wait in a queue, hands on the hips are
    /// paused, a slumped body failed, and whoever is away has its back to the desk. Other states keep the idle pose.
    /// </summary>
    internal static GraphicsCastStance For(string? state) => state switch
    {
        "waiting" => new("raised-hand", 0, -.08, default, new(-2.7, .1, -.35, 0)),
        "queued" => new("folded-arms", 0, 0, Folded, Folded),
        "paused" => new("hands-on-hips", -.03, 0, OnHip, OnHip),
        "failed" => new("slumped", .24, .42, Limp, Limp),
        "away" => new("facing-out", 0, 0, default, default, FacesOut: true),
        _ => new("idle", 0, 0, default, default),
    };

    /// <summary>The next weight of the stance, from 0 (idle) to 1, reached in about a third of a second.</summary>
    internal static double Ease(double weight, bool settled, double delta) =>
        Math.Clamp(weight + (settled ? 3 : -3) * Math.Max(0, delta), 0, 1);
}
