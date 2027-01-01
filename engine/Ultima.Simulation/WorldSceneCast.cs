namespace Ultima.Terrain;

/// <summary>
/// Characters of an authored scene that the engine places and moves from outside data: each has a seat, and
/// two that have an open exchange meet, at a meeting place while one is free or at the second one's seat.
/// The engine walks them there along the scene's open floor, at a person's pace.
/// </summary>
internal sealed partial class WorldSceneCast
{
    private const double Pace = 1.25, Arrived = .05, Beside = .85, Overflow = .9;
    private readonly Dictionary<int, Member> _members = [];
    private double[] _seats = [], _meetings = [];
    private WorldSceneNavigation? _navigation;

    /// <summary>Bounds and solid boxes of the scene, as the movement code receives them.</summary>
    internal void SetScene(ReadOnlySpan<double> bounds, ReadOnlySpan<double> boxes) =>
        _navigation = bounds.Length == 4 ? new WorldSceneNavigation(bounds, boxes) : null;

    /// <summary>Seats are x, z, yaw each; a meeting place is two of those, one per side.</summary>
    internal void Configure(double[] seats, double[] meetings)
    {
        (_seats, _meetings) = (seats, meetings);
        // Existing members keep their position when a new snapshot reassigns their seats.
    }

    /// <summary>The home of each character in roster order, and the meeting seats, two per place.</summary>
    internal void Configure(WorldCastSeat[] homes, WorldCastSeat[] meetings) => Configure(Flat(homes), Flat(meetings));

    private static double[] Flat(WorldCastSeat[] seats)
    {
        var flat = new double[seats.Length * 3];
        for (var i = 0; i < seats.Length; i++) (flat[i * 3], flat[i * 3 + 1], flat[i * 3 + 2]) = (seats[i].X, seats[i].Z, seats[i].Yaw);
        return flat;
    }

    internal int Count => _members.Count;

    /// <summary>Where a character is headed: x, z and the way it faces there.</summary>
    internal (double X, double Z, double Yaw)? Destination(int serial) => _members.TryGetValue(serial, out var member)
        ? (member.DestinationX, member.DestinationZ, member.DestinationYaw) : null;

    /// <summary>
    /// Sets where each character should be. Serials are in roster order, which is the order of the seats;
    /// exchanges are pairs of roster indices, the one who started it first.
    /// </summary>
    internal void Plan(ReadOnlySpan<int> serials, ReadOnlySpan<int> exchanges, int hostIndex = -1)
    {
        var wanted = new (double X, double Z, double Yaw)[serials.Length];
        for (var i = 0; i < serials.Length; i++) wanted[i] = Seat(i);
        var busy = new bool[serials.Length];
        var visitors = new int[serials.Length];
        var meeting = 0;
        for (var i = 0; i + 1 < exchanges.Length; i += 2)
        {
            int from = exchanges[i], to = exchanges[i + 1];
            if (from < 0 || to < 0 || from >= serials.Length || to >= serials.Length || from == to) continue;
            // An exchange involving the attendant takes place beside the counter.
            if (from == hostIndex) (from, to) = (to, from);
            if (busy[from]) continue;
            if (to != hostIndex && !busy[to] && visitors[to] == 0 && (meeting + 1) * 6 <= _meetings.Length)
            {
                var place = _meetings.AsSpan(meeting++ * 6, 6);
                (wanted[from], wanted[to]) = ((place[0], place[1], place[2]), (place[3], place[4], place[5]));
                busy[from] = busy[to] = true;
                continue;
            }
            // No free meeting place, or the other is already in one: stand beside where the other is.
            var host = wanted[to];
            var side = (visitors[to] % 2 == 0 ? 1 : -1) * (1 + visitors[to] / 2) * Beside;
            var (x, z) = (host.X + Math.Cos(host.Yaw) * side, host.Z - Math.Sin(host.Yaw) * side);
            wanted[from] = (x, z, Math.Atan2(host.X - x, host.Z - z));
            visitors[to]++;
            busy[from] = true;
        }

        var present = new HashSet<int>();
        for (var i = 0; i < serials.Length; i++)
        {
            present.Add(serials[i]);
            if (!_members.TryGetValue(serials[i], out var member)) _members[serials[i]] = member = new Member();
            if (member.Placed && member.DestinationX == wanted[i].X && member.DestinationZ == wanted[i].Z && member.DestinationYaw == wanted[i].Yaw) continue;
            (member.DestinationX, member.DestinationZ, member.DestinationYaw) = wanted[i];
            member.Path = null;
            member.Corner = 0;
        }
        foreach (var gone in _members.Keys.Where(serial => !present.Contains(serial)).ToArray()) _members.Remove(gone);
    }

    /// <summary>Moves every character one step and hands the engine's avatars their new targets.</summary>
    internal PlayerRemoteAvatars Advance(PlayerRemoteAvatars avatars, double delta)
    {
        foreach (var (serial, member) in _members)
        {
            if (!member.Placed)
            {
                // A character appears at its place; it does not walk in from where the engine first put it.
                (member.X, member.Z, member.Placed) = (member.DestinationX, member.DestinationZ, true);
                avatars.Target(serial, member.X, member.Z, member.DestinationYaw);
                continue;
            }
            var remaining = double.Hypot(member.DestinationX - member.X, member.DestinationZ - member.Z);
            if (remaining <= Arrived)
            {
                avatars.Target(serial, member.DestinationX, member.DestinationZ, member.DestinationYaw);
                continue;
            }
            member.Path ??= _navigation?.Path(member.X, member.Z, member.DestinationX, member.DestinationZ)
                ?? [member.DestinationX, member.DestinationZ];
            if (member.Path.Length == 0) member.Path = [member.DestinationX, member.DestinationZ];
            member.Corner = Math.Min(member.Corner, member.Path.Length / 2 - 1);
            var step = Pace * Math.Max(0, delta);
            var heading = member.DestinationYaw;
            while (step > 0)
            {
                double cornerX = member.Path[member.Corner * 2], cornerZ = member.Path[member.Corner * 2 + 1];
                var distance = double.Hypot(cornerX - member.X, cornerZ - member.Z);
                if (distance > 1e-6) heading = Math.Atan2(cornerX - member.X, cornerZ - member.Z);
                if (distance > step)
                {
                    (member.X, member.Z) = (member.X + (cornerX - member.X) * step / distance, member.Z + (cornerZ - member.Z) * step / distance);
                    break;
                }
                (member.X, member.Z) = (cornerX, cornerZ);
                step -= distance;
                if (member.Corner == member.Path.Length / 2 - 1)
                {
                    // The path ends at the open cell nearest the destination; the last stretch is direct.
                    member.Path = [member.DestinationX, member.DestinationZ];
                    member.Corner = 0;
                    if (double.Hypot(member.DestinationX - member.X, member.DestinationZ - member.Z) <= Arrived) break;
                }
                else member.Corner++;
            }
            avatars.Target(serial, member.X, member.Z, heading);
        }
        return avatars;
    }

    // A seat by roster index; characters beyond the seats stand in a line past the last one.
    private (double X, double Z, double Yaw) Seat(int index)
    {
        var seats = _seats.Length / 3;
        if (seats == 0) return (index * Overflow, 0, 0);
        if (index < seats) return (_seats[index * 3], _seats[index * 3 + 1], _seats[index * 3 + 2]);
        var last = _seats.AsSpan((seats - 1) * 3, 3);
        var along = (index - seats + 1) * Overflow;
        return (last[0] + Math.Cos(last[2]) * along, last[1] - Math.Sin(last[2]) * along, last[2]);
    }
}
