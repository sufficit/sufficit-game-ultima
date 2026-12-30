using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How a room is lit: its lamps, and the soft daylight that fills it. Colours are linear.</summary>
internal static class WorldRoomLight
{
    /// <summary>The warm colour of a room's lamps.</summary>
    internal static readonly Vector3 LampColour = new(1, .94f, .84f);

    /// <summary>How far a lamp reaches, in metres.</summary>
    internal const float LampRange = 8;

    /// <summary>The colour of the daylight in a room.</summary>
    internal static readonly Vector3 SunColour = new(.8f, .88f, 1);

    /// <summary>How strong the daylight in a room is.</summary>
    internal const float SunIntensity = .27f;

    /// <summary>The way the daylight travels, in the engine's axes; not normalized.</summary>
    internal static readonly (double X, double Y, double Z) SunTravel = (.4, -1, -.6);

    /// <summary>The strength of a lamp, from the one its room asks for.</summary>
    internal static float Lamp(double intensity) => (float)intensity * 16;

    /// <summary>The light that comes from all around, for the player's ambient setting in percent.</summary>
    internal static float Ambient(int percent) => .72f * percent / 100;
}
