namespace Ultima.Terrain;

/// <summary>The boxes of an authored room that keep the rain off a character, in engine coordinates.</summary>
internal sealed class WorldRoomShelter
{
    /// <summary>Height above the feet that a box must clear to be over the head.</summary>
    internal const double HeadHeight = 1.78;

    /// <summary>A box shelters only when it is wider and deeper than this.</summary>
    internal const double MinimumSpan = 1;

    private readonly List<(double X, double Z, double HalfWidth, double HalfDepth, double Bottom)> _roofs = [];

    /// <summary>Adds a box by its centre and size. One too narrow to shelter is left out.</summary>
    internal void Add(double x, double y, double z, double width, double height, double depth)
    {
        if (width > MinimumSpan && depth > MinimumSpan) _roofs.Add((x, z, width / 2, depth / 2, y - height / 2));
    }

    /// <summary>Whether a box is over the head of a character whose feet are at this place.</summary>
    internal bool Covers(double x, double feet, double z)
    {
        foreach (var roof in _roofs)
            if (roof.Bottom > feet + HeadHeight && Math.Abs(roof.X - x) < roof.HalfWidth && Math.Abs(roof.Z - z) < roof.HalfDepth)
                return true;
        return false;
    }
}
