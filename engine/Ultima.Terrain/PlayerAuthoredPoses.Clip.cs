namespace Ultima.Terrain;

internal static partial class PlayerAuthoredPoses
{
    /// <param name="Rate">Frames per second.</param>
    /// <param name="Duration">Seconds.</param>
    internal sealed record Clip(string Name, double Rate, double Duration, short[] Keys)
    {
        internal int Frames => Keys.Length / Stride;
    }
}
