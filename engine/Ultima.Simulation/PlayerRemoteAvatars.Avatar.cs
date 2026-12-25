namespace Ultima.Terrain;

internal sealed partial class PlayerRemoteAvatars
{
    private sealed class Avatar(int nameLength, double x, double y, double z, double yaw)
    {
        internal readonly int NameLength = nameLength;
        internal double X = x, Y = y, Z = z, Yaw = yaw;
        internal double TargetX, TargetZ, TargetYaw;
        internal double Phase, Weight, Clock, Elapsed, Travel, Stumble, BlockedTime;
        internal bool HasTarget, ForcePose = true, Near;
        internal int Revision = -1;
        internal GroundSample Ground, Left, Right;
    }
}
