namespace Ultima.Terrain;

/// <summary>
/// Chooses the place of each character of an authored scene: the counter, a visitor's spot, a meeting, the lounge
/// or a desk. Meetings hold two seats each, one per side.
/// </summary>
internal sealed class WorldCastPlaces(WorldCastSeat[] seats, WorldCastSeat[] meetings, WorldCastSeat[] lounge, WorldCastSeat? reception)
{
    private const double VisitorGap = .8, CounterGap = 1.65, Overflow = .9;

    /// <summary>The meeting seats, two per place.</summary>
    internal WorldCastSeat[] Meetings => meetings;

    /// <summary>The first character assigned to the counter, or -1.</summary>
    internal int Host(ReadOnlySpan<WorldCastEntry> roster)
    {
        if (reception is null) return -1;
        for (var i = 0; i < roster.Length; i++)
            if (roster[i].Station == "reception") return i;
        return -1;
    }

    /// <summary>The place of each character, in roster order.</summary>
    internal WorldCastSeat[] Homes(ReadOnlySpan<WorldCastEntry> roster, int host)
    {
        var homes = new WorldCastSeat[roster.Length];
        var resting = 0;
        for (var i = 0; i < roster.Length; i++) homes[i] = Home(roster[i], i, host, ref resting);
        return homes;
    }

    /// <summary>Whoever receives, visits or meets is with someone, so the body does not show the state.</summary>
    internal static bool Alone(WorldCastEntry entry, int index, int host) =>
        index != host && entry.Station is not ("reception" or "visitor" or "meeting");

    /// <summary>The desk a task belongs to, or null for a visitor with no desk.</summary>
    internal WorldCastSeat? Desk(WorldCastEntry entry, int index, int host)
    {
        if (index == host) return reception;
        var desk = entry.Desk < 0 && entry.Station is null ? index : entry.Desk;
        return desk >= 0 && desk < seats.Length ? seats[desk] : null;
    }

    /// <summary>Where the line of a task stands, on the ground at its desk, or null when it follows the body.</summary>
    internal (double X, double Y, double Z)? TaskPlace(WorldCastEntry entry, int index, int host, WorldGround ground) =>
        Desk(entry, index, host) is { } desk
            ? (desk.X, ground.Surface.Height(desk.X, desk.Z) + PlayerSimulation.StandGap, desk.Z) : null;

    private WorldCastSeat Home(WorldCastEntry entry, int index, int host, ref int resting)
    {
        var (station, state, spot, desk) = entry;
        if (index == host && reception is { } own) return own with { Slide = 0 };
        if (spot >= 0 && station == "visitor" && reception is { } counter)
            return new(counter.X + (spot % 3 - 1) * VisitorGap, counter.Z + CounterGap + spot / 3 * VisitorGap, Math.PI);
        if (spot >= 0 && station == "meeting" && spot / 2 < meetings.Length / 2) return meetings[spot] with { Slide = 0 };
        if (spot >= 0 && station == "lounge" && spot < lounge.Length) return lounge[spot];
        if (spot < 0 && state is "idle" or "paused" && resting < lounge.Length) return lounge[resting++];
        if (desk < 0) desk = index;
        if (desk < seats.Length) return state == "working" ? seats[desk] : seats[desk] with { Slide = 0 };
        // Characters beyond the desks stand in a line past the last one.
        var last = seats[^1];
        var offset = (desk - seats.Length + 1) * Overflow;
        return new(last.X + Math.Cos(last.Yaw) * offset, last.Z - Math.Sin(last.Yaw) * offset, last.Yaw);
    }
}
