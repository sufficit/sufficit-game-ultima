namespace Ultima.Terrain;

// The other players around this one.
internal sealed partial class PlayerSession
{
    // limit is the outdoor world half size, NaN in an authored scene (see WorldRemoteSpawn.Target).
    internal bool TargetRemote(int id, double x, double z, double yaw, double limit)
    {
        if (!double.IsFinite(x) || !double.IsFinite(z) || !double.IsFinite(yaw)) return false;
        (x, z) = WorldRemoteSpawn.Target(x, z, limit);
        var (sceneX, sceneZ) = Movement.ClampPosition(x, z);
        return RemoteAvatars!.Target(id, sceneX, sceneZ, yaw);
    }
}
