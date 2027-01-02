namespace Ultima.Terrain;

/// <summary>
/// The other players drawn in the scene, and the characters that stand as one. It applies what the live session tells
/// and keeps what the view drew for each one, by serial.
/// </summary>
/// <param name="session">Lists the other players and moves them.</param>
/// <param name="draw">Draws the body of an id at its first place.</param>
/// <param name="joined">Someone joined, with the name to show, if any. The body is already listed.</param>
/// <param name="drop">Removes what was drawn for a serial. The body is no longer listed.</param>
internal sealed class WorldRemoteLayer<T>(PlayerSession session, Func<string, (double X, double Y, double Z), T> draw,
    Action<int, string?> joined, Action<int, T> drop) where T : class
{
    private readonly Dictionary<int, (int Serial, string Id, T Drawn)> _drawn = [];

    /// <summary>How many are drawn.</summary>
    internal int Count => _drawn.Count;

    /// <summary>Everyone drawn.</summary>
    internal Dictionary<int, (int Serial, string Id, T Drawn)>.ValueCollection All => _drawn.Values;

    /// <summary>What was drawn for a serial that is here.</summary>
    internal T this[int serial] => _drawn[serial].Drawn;

    /// <summary>What was drawn for a serial, or null when it is not here.</summary>
    internal T? Find(int serial) => _drawn.TryGetValue(serial, out var remote) ? remote.Drawn : null;

    /// <summary>What was drawn for an id, or null when it is not here.</summary>
    internal T? Find(string id) => session.RemoteSerial(id) is { } serial ? Find(serial) : null;

    /// <summary>Applies the updates in order. A pose of someone unknown adds that player first.</summary>
    internal void Apply(IEnumerable<WorldRemoteUpdate> updates, WorldGround ground)
    {
        foreach (var update in updates)
        {
            if (update.Op == "remove")
            {
                Leave(update.Id);
                continue;
            }
            Join(update.Id, update.Name, ground);
            if (update.Op == "pose") session.MoveRemote(update);
        }
    }

    /// <summary>Adds someone, unless already here, and gives the serial.</summary>
    internal int Join(string id, string? name, WorldGround ground)
    {
        if (session.JoinRemote(id, name, ground) is not { } place) return session.RemoteSerial(id)!.Value;
        _drawn.Add(place.Serial, (place.Serial, id, draw(id, (place.X, place.Y, place.Z))));
        joined(place.Serial, name);
        return place.Serial;
    }

    /// <summary>Removes someone; nothing happens when that id is not here.</summary>
    internal void Leave(string id)
    {
        if (session.RemoteSerial(id) is not { } serial) return;
        session.LeaveRemote(id);
        if (_drawn.Remove(serial, out var remote)) drop(serial, remote.Drawn);
    }

    /// <summary>Changes what is drawn for everyone, when the model of the bodies arrives.</summary>
    internal void Redraw(Func<string, T, T> redraw)
    {
        foreach (var (serial, id, drawn) in _drawn.Values.ToArray()) _drawn[serial] = (serial, id, redraw(id, drawn));
    }
}
