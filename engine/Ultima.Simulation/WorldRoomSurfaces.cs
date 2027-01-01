using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The surfaces of an authored room: boxes of one colour and finish are one surface, and the boxes of a station stand
/// apart so the chosen station can be marked. A view draws each surface in the colour given here.
/// </summary>
internal sealed class WorldRoomSurfaces
{
    /// <summary>The colour that marks the chosen station.</summary>
    internal static readonly Vector3 Chosen = WorldColour.Read("#397B78");

    private readonly string[] _stations;
    private readonly bool _walked;
    private readonly List<Surface> _all = [];
    private readonly Dictionary<(string Colour, string? Finish, string? Station), Surface> _byLook = [];

    /// <summary>Starts a room with its stations, the first one chosen. A room the player walks in marks no station.</summary>
    internal WorldRoomSurfaces(string[] stations, bool walked)
    {
        _stations = stations;
        _walked = walked;
        Station = stations.Length > 0 ? stations[0] : "";
    }

    /// <summary>The chosen station; empty in a room without stations.</summary>
    internal string Station { get; private set; }

    /// <summary>The surfaces, in the order their first boxes were added.</summary>
    internal IReadOnlyList<Surface> All => _all;

    /// <summary>Adds a box to the surface that shares its colour, finish and station.</summary>
    internal void Add(Box box, string colour, string? finish, string? station)
    {
        var key = (colour, finish, _walked ? null : station);
        if (!_byLook.TryGetValue(key, out var surface))
            _all.Add(_byLook[key] = surface = new Surface(colour, finish, key.Item3));
        surface.Boxes.Add(box);
    }

    /// <summary>Chooses a station; one the room does not have is refused and changes nothing.</summary>
    internal bool Choose(string station)
    {
        if (Array.IndexOf(_stations, station) < 0) return false;
        Station = station;
        return true;
    }

    /// <summary>The colour and opacity a surface shows now.</summary>
    internal Vector4 Colour(Surface surface) =>
        new(surface.Station is not null && surface.Station == Station ? Chosen : surface.Own, surface.Look.Opacity);

    /// <summary>The centre and the size of a box, in metres.</summary>
    internal readonly record struct Box(double X, double Y, double Z, double Width, double Height, double Depth);

    /// <summary>Boxes that look alike.</summary>
    internal sealed class Surface(string colour, string? finish, string? station)
    {
        internal string Name { get; } = $"interior:{colour}:{finish}";
        internal string? Finish { get; } = finish;
        internal string? Station { get; } = station;
        internal WorldRoomFinish Look { get; } = WorldRoomFinish.Of(finish);
        internal Vector3 Own { get; } = WorldColour.Read(colour);
        internal List<Box> Boxes { get; } = [];

        /// <summary>The light the surface gives off, in its own colour.</summary>
        internal Vector3 Glow => Own * Look.Glow;
    }
}
