using System.Numerics;

namespace Ultima.Terrain;

/// <summary>An open conversation between two characters, by their places in the roster.</summary>
internal readonly record struct WorldCastExchange(int From, int To, string Title)
{
    /// <summary>How close to one of the two the player reads the title, in metres on the ground.</summary>
    internal const double ReadingDistance = 3;

    /// <summary>How high above the feet the line between the two runs, in metres.</summary>
    internal const float LineHeight = 1.1f;

    /// <summary>How high above the middle of the two the title stands, in metres.</summary>
    internal const float TitleHeight = 2.25f;

    /// <summary>How tall the title is, in metres.</summary>
    internal const float TitleTall = .16f;

    /// <summary>The colour of the mark on the title's plate.</summary>
    internal const uint TitleTone = 0x6bc2bf;

    /// <summary>Most letters of the title that are shown.</summary>
    internal const int TitleLetters = 32;

    /// <summary>The colour of the line between the two, and how opaque it is.</summary>
    internal static Vector4 LineColour { get; } = new(.15f, .54f, .52f, .85f);

    /// <summary>Whether a player at (x, z) is near enough to either character to read the title.</summary>
    internal static bool Readable(double x, double z, double fromX, double fromZ, double toX, double toZ) =>
        Math.Min(Square(x - fromX) + Square(z - fromZ), Square(x - toX) + Square(z - toZ)) < ReadingDistance * ReadingDistance;

    /// <summary>
    /// The line between the two, from the places of their feet in any axes with Y up: where it starts, its direction and
    /// its length in metres. Nothing when they stand on the same place.
    /// </summary>
    internal static (Vector3 Start, Vector3 Direction, float Length)? Line(Vector3 from, Vector3 to)
    {
        var offset = to - from;
        var length = offset.Length();
        return length > .001f ? (from + Vector3.UnitY * LineHeight, offset / length, length) : null;
    }

    /// <summary>Where the title stands: above the middle of the two, in the axes of their places.</summary>
    internal static Vector3 TitlePlace(Vector3 from, Vector3 to) => (from + to) * .5f + Vector3.UnitY * TitleHeight;

    private static double Square(double value) => value * value;
}
