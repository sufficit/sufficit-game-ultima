namespace Ultima.Terrain;

/// <summary>
/// An authored room built from its boxes, in engine coordinates: what stops the player and the camera, what keeps the
/// rain off and which surfaces a view draws. It uses no renderer type.
/// </summary>
internal sealed class WorldRoom
{
    /// <param name="stations">The stations of the room, the first one chosen.</param>
    /// <param name="walk">Minimum and maximum X, then Z, of the walking area; empty when the player does not walk here.</param>
    internal WorldRoom(string[] stations, double[] walk)
    {
        if (walk.Length is not (0 or 4)) throw new ArgumentException("The walking area has four limits or none.", nameof(walk));
        Walk = walk;
        Surfaces = new(stations, walk.Length == 4);
    }

    /// <summary>The limits of the walking area, or empty.</summary>
    internal double[] Walk { get; }

    /// <summary>What stops the player, and what stops the camera.</summary>
    internal WorldRoomSolids Solids { get; } = new();

    /// <summary>What keeps the rain off a character.</summary>
    internal WorldRoomShelter Shelter { get; } = new();

    /// <summary>What a view draws.</summary>
    internal WorldRoomSurfaces Surfaces { get; }

    /// <summary>Adds a drawn box. Every drawn box can shelter; only a solid one stops the player and the camera.</summary>
    internal void Add(WorldRoomSurfaces.Box box, string colour, string? finish, string? station, bool solid)
    {
        if (solid) Solids.AddVisible(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth);
        Shelter.Add(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth);
        Surfaces.Add(box, colour, finish, station);
    }

    /// <summary>Adds a box that is not drawn and stops only the player. These go in after the drawn ones.</summary>
    internal void AddInvisible(WorldRoomSurfaces.Box box) =>
        Solids.AddInvisible(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth);
}
