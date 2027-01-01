using System.Numerics;

namespace Ultima.Terrain;

internal sealed partial class WorldRoomSurfaces
{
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
