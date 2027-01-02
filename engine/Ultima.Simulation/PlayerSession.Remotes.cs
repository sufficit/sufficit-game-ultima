namespace Ultima.Terrain;

// The other players around this one.
internal sealed partial class PlayerSession
{
    private readonly Dictionary<string, int> _remoteSerials = new(StringComparer.Ordinal);
    private int _nextRemoteSerial;

    /// <summary>
    /// Adds another player at a waiting place on the ground and gives its serial and place, or null when that player
    /// is already here. A serial is not used again until the list is reset.
    /// </summary>
    internal (int Serial, double X, double Y, double Z)? JoinRemote(string id, string? name, WorldGround ground)
    {
        var serial = _nextRemoteSerial;
        if (!_remoteSerials.TryAdd(id, serial)) return null;
        _nextRemoteSerial++;
        var (x, z) = WorldRemoteSpawn.Slot(serial);
        var y = ground.Surface.Height(x, z) + PlayerSimulation.StandGap;
        RemoteAvatars!.Add(serial, name?.Length ?? 0, x, y, z, 0);
        return (serial, x, y, z);
    }

    /// <summary>The serial of another player, or null when that player is not here.</summary>
    internal int? RemoteSerial(string id) => _remoteSerials.TryGetValue(id, out var serial) ? serial : null;

    /// <summary>Forgets the other players: a new scene starts empty, while this session outlives scenes.</summary>
    internal void ResetRemotes()
    {
        foreach (var serial in _remoteSerials.Values) RemoteAvatars?.Remove(serial);
        _remoteSerials.Clear();
        _nextRemoteSerial = 0;
    }

    /// <summary>Removes another player; false when that player is not here.</summary>
    internal bool LeaveRemote(string id)
    {
        if (!_remoteSerials.Remove(id, out var serial)) return false;
        RemoteAvatars!.Remove(serial);
        return true;
    }

    /// <summary>Sends another player to its last reported pose. A pose without a direction has yaw 0.</summary>
    internal void MoveRemote(WorldRemoteUpdate update)
    {
        if (_remoteSerials.TryGetValue(update.Id, out var serial))
            TargetRemote(serial, update.X, update.Z, double.IsFinite(update.Yaw) ? update.Yaw : 0, double.NaN);
    }

    // Reused between frames and resized only when a player joins or leaves, so the lantern rule reserves no memory
    // per frame.
    private double[] _avatarPositions = [];

    /// <summary>
    /// Where everyone stands on the horizontal plane, as (x, z) pairs: this player at the given place first, then the
    /// others. The next call overwrites the values.
    /// </summary>
    internal ReadOnlySpan<double> AvatarPositions(double x, double z)
    {
        var size = 2 + (RemoteAvatars?.Count ?? 0) * 2;
        if (_avatarPositions.Length != size) _avatarPositions = new double[size];
        (_avatarPositions[0], _avatarPositions[1]) = (x, z);
        RemoteAvatars?.CopyPositions(_avatarPositions.AsSpan(2));
        return _avatarPositions;
    }

    // limit is the outdoor world half size, NaN in an authored scene (see WorldRemoteSpawn.Target).
    internal bool TargetRemote(int id, double x, double z, double yaw, double limit)
    {
        if (!double.IsFinite(x) || !double.IsFinite(z) || !double.IsFinite(yaw)) return false;
        (x, z) = WorldRemoteSpawn.Target(x, z, limit);
        var (sceneX, sceneZ) = Movement.ClampPosition(x, z);
        return RemoteAvatars!.Target(id, sceneX, sceneZ, yaw);
    }
}
