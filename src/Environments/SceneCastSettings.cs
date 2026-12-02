namespace Ultima.Environments;

/// <summary>
/// Places for characters the scene receives from outside data: a seat for each, in roster order, and the
/// places where two of them meet while they have an open exchange.
/// </summary>
public sealed record SceneCastSettings(SceneSeat[] Seats, SceneMeeting[]? Meetings = null, SceneSeat[]? Lounge = null, SceneSeat? Reception = null)
{
    internal bool IsValid() => Seats is { Length: >= 1 and <= 64 } && Seats.All(Valid) &&
        (Reception is null || Valid(Reception)) && (Lounge is null || Lounge.Length <= 32 && Lounge.All(Valid)) &&
        (Meetings is null || Meetings.Length <= 16 && Meetings.All(meeting => meeting is not null && Valid(meeting.A) && Valid(meeting.B)));

    private static bool Valid(SceneSeat? seat) => seat is not null && Math.Abs(seat.X) <= 500 && Math.Abs(seat.Z) <= 500 && Math.Abs(seat.Yaw) <= 7 && Math.Abs(seat.Slide) <= 1;
}
