namespace Ultima.Terrain;

/// <summary>
/// The characters of an authored scene. It applies each roster: who leaves, who joins, where each one goes, and which
/// labels changed. The view only draws what the calls below tell it.
/// </summary>
/// <param name="join">Adds the body of a character, by key, unless it is already here, and gives its serial.</param>
/// <param name="leave">Removes the body of a character, by serial and key.</param>
/// <param name="label">The label of a character changed.</param>
/// <param name="task">What a character is doing, and the desk its task line stands over, if any.</param>
internal sealed class WorldCastMembers(Func<string, int> join, Action<int, string> leave, Action<int, WorldCastMember> label,
    Action<int, WorldCastTask, (double X, double Y, double Z)?> task)
{
    /// <summary>What sets the key of a character apart from the key of another player.</summary>
    internal const string Prefix = "cast:";

    private readonly Dictionary<int, WorldCastMember> _members = [];

    /// <summary>How much the pose of a serial lowers its body, in metres; 0 for other players.</summary>
    internal float Drop(int serial) => _members.TryGetValue(serial, out var member) ? member.Pose.Drop : 0;

    /// <summary>Applies a roster and says who is here now.</summary>
    internal WorldCastArrangement Arrange(WorldCastRoster roster, WorldCastPlaces places, WorldGround ground)
    {
        foreach (var (serial, member) in _members.Where(pair => !roster.Contains(pair.Value.Id)).ToArray())
        {
            _members.Remove(serial);
            leave(serial, Prefix + member.Id);
        }

        var entries = roster.Places();
        var host = places.Host(entries);
        var seats = places.Homes(entries, host);
        var serials = new int[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var (id, name, _, entry) = roster.Characters[i];
            var serial = serials[i] = join(Prefix + id);
            if (!_members.TryGetValue(serial, out var member)) _members.Add(serial, member = new WorldCastMember(id));
            seats[i] = member.Pose.Settle(seats[i], WorldCastPlaces.Alone(entries[i], i, host) ? entries[i].State : null);
            // The name seeds the looks the entry leaves out: changing it would change every face.
            member.Style = WorldCastStyle.Read(entry, "remote-" + Prefix + id);
            var doing = WorldCastTask.Read(entry);
            var shown = WorldCastLabel.Read(name, doing, entry);
            if (member.Label != shown)
            {
                member.Label = shown;
                label(serial, member);
            }
            // Without a task, or for a visitor with no desk, the line follows the body instead.
            task(serial, doing, doing.Title.Length > 0 ? places.TaskPlace(entries[i], i, host, ground) : null);
        }
        return new(serials, seats, host);
    }
}
