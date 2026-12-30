namespace Ultima.Terrain;

/// <summary>An open conversation between two characters, by their places in the roster.</summary>
internal readonly record struct WorldCastExchange(int From, int To, string Title)
{
    /// <summary>How close to one of the two the player reads the title, in metres on the ground.</summary>
    internal const double ReadingDistance = 3;

    /// <summary>Whether a player at (x, z) is near enough to either character to read the title.</summary>
    internal static bool Readable(double x, double z, double fromX, double fromZ, double toX, double toZ) =>
        Math.Min(Square(x - fromX) + Square(z - fromZ), Square(x - toX) + Square(z - toZ)) < ReadingDistance * ReadingDistance;

    private static double Square(double value) => value * value;
}
