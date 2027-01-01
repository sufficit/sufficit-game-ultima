namespace Ultima.Terrain;

/// <summary>One avatar in the frame of <see cref="PlayerRemoteAvatars.Tick"/>, read by name instead of by position.</summary>
internal readonly ref struct PlayerRemoteRow(ReadOnlySpan<double> frame, int index)
{
    private readonly ReadOnlySpan<double> _row = frame.Slice(index * PlayerRemoteAvatars.Stride, PlayerRemoteAvatars.Stride);

    /// <summary>How many avatars a frame holds.</summary>
    internal static int Count(ReadOnlySpan<double> frame) => frame.Length / PlayerRemoteAvatars.Stride;

    internal int Serial => (int)_row[0];
    internal double X => _row[1];

    /// <summary>The body's height, lowered on a slope or in a stride until both feet reach the ground.</summary>
    internal double Y => _row[2];

    internal double Z => _row[3];
    internal double Yaw => _row[4];

    /// <summary>Whether the pose values below were computed in this frame; a distant avatar is posed less often.</summary>
    internal bool PoseReady => ((int)_row[5] & PlayerRemoteAvatars.PoseReady) != 0;

    internal double TorsoX => _row[6];
    internal double TorsoZ => _row[7];
    internal double HeadX => _row[8];
    internal double Blink => _row[9];
    internal double LeftArm => _row[10];
    internal double RightArm => _row[11];

    /// <summary>The six leg angles, left leg first.</summary>
    internal ReadOnlySpan<double> Legs => _row[12..];
}
