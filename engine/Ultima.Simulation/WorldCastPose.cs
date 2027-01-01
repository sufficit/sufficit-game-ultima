namespace Ultima.Terrain;

/// <summary>
/// Whether a character of an authored scene sits, stands or shows its state with the body, and how far it is into
/// that stance. The view only turns the answer into joint angles.
/// </summary>
internal sealed class WorldCastPose
{
    private const string Idle = "idle";
    private const double Near = .12, Facing = .98, Rate = 3;
    private const float BackDrop = .12f, FrontDrop = .23f;
    private WorldCastSeat? _seat;
    private WorldCastSeat _home;
    private string _next = Idle;

    /// <summary>The state the body shows, or "idle".</summary>
    internal string State { get; private set; } = Idle;

    /// <summary>How much of the state shows, from 0 (idle pose) to 1.</summary>
    internal double Weight { get; private set; }

    /// <summary>The way to the cushion while seated; zero while standing.</summary>
    internal double Slide { get; private set; }

    /// <summary>How far the seated body goes down, in metres.</summary>
    internal float Drop { get; private set; }

    /// <summary>The six leg angles of a seated body, left leg first.</summary>
    internal static ReadOnlySpan<double> SeatedLegs => [-1.48, 1.5, 0, -1.48, 1.5, 0];

    /// <summary>How far both shoulders of a seated body pitch forward, in radians.</summary>
    internal const double SeatedShoulder = -.38;

    /// <summary>How far both elbows bend: the forearms rest while seated and hang straight while standing.</summary>
    internal double Elbow => Slide == 0 ? 0 : -.9;

    /// <summary>Gives the character its place and state. Returns the place, turned around for whoever is away.</summary>
    internal WorldCastSeat Settle(WorldCastSeat place, string? state)
    {
        _seat = place.Slide == 0 ? null : place;
        _next = state is "waiting" or "queued" or "paused" or "failed" or "away" ? state : Idle;
        return _home = _next == "away" && place.Slide == 0 ? place with { Yaw = place.Yaw + Math.PI } : place;
    }

    /// <summary>
    /// Follows the body for one frame. Seat and Stance tell which part of the pose the view must apply, including
    /// the frame that returns it to the idle pose.
    /// </summary>
    internal (bool Seat, bool Stance) Advance(double x, double z, double yaw, double delta)
    {
        var (drop, weight) = (Drop, Weight);
        Slide = _seat is { } seat && At(seat, x, z, yaw) ? seat.Slide : 0;
        Drop = Slide == 0 ? 0 : Slide < 0 ? BackDrop : FrontDrop;
        // A new stance starts from the idle pose, after the previous one has eased out.
        if (Weight == 0) State = _next;
        Weight = Slide != 0 ? 0 : Ease(Weight, State == _next && At(_home, x, z, yaw), delta);
        return (Drop != 0 || drop != 0, Slide == 0 && (Weight != 0 || weight != 0));
    }

    /// <summary>The next weight of a stance, from 0 (idle) to 1, reached in about a third of a second.</summary>
    internal static double Ease(double weight, bool settled, double delta) =>
        Math.Clamp(weight + (settled ? Rate : -Rate) * Math.Max(0, delta), 0, 1);

    private static bool At(WorldCastSeat place, double x, double z, double yaw) =>
        double.Hypot(x - place.X, z - place.Z) < Near && Math.Cos(yaw - place.Yaw) > Facing;
}
