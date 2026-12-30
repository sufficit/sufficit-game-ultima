namespace Ultima.Terrain;

/// <summary>
/// The solid boxes of an authored room, in engine coordinates: what stops the player, and what stops the camera.
/// </summary>
internal sealed class WorldRoomSolids
{
    private readonly List<double> _bounds = [];

    /// <summary>Boxes that are drawn. They come first, hold a step and stop the camera.</summary>
    internal int Visible { get; private set; }

    /// <summary>Every box as minimum and maximum X, Y and Z, the drawn ones first.</summary>
    internal double[] Bounds => _bounds.ToArray();

    /// <summary>Adds a drawn box by its centre and size. Drawn boxes go in before the invisible ones.</summary>
    internal void AddVisible(double x, double y, double z, double width, double height, double depth)
    {
        if (_bounds.Count != Visible * 6) throw new InvalidOperationException("Drawn boxes go in before the invisible ones.");
        Add(x, y, z, width, height, depth);
        Visible++;
    }

    /// <summary>Adds a box that stops the player and not the camera, by its centre and size.</summary>
    internal void AddInvisible(double x, double y, double z, double width, double height, double depth)
        => Add(x, y, z, width, height, depth);

    /// <summary>
    /// Camera distance allowed from a target along a unit direction, never more than <paramref name="reach"/>.
    /// A box that holds the target does not count.
    /// </summary>
    internal double CameraReach(double x, double y, double z, double dx, double dy, double dz, double reach)
    {
        for (var box = 0; box < Visible; box++)
        {
            var i = box * 6;
            double near = 0, far = double.PositiveInfinity;
            if (Slab(x, dx, _bounds[i], _bounds[i + 1], ref near, ref far)
                && Slab(y, dy, _bounds[i + 2], _bounds[i + 3], ref near, ref far)
                && Slab(z, dz, _bounds[i + 4], _bounds[i + 5], ref near, ref far)
                && near > 0)
                reach = Math.Min(reach, Math.Max(PlayerCameraTrace.MinimumDistance, near - PlayerCameraTrace.Clearance));
        }
        return reach;
    }

    private void Add(double x, double y, double z, double width, double height, double depth)
        => _bounds.AddRange([x - width / 2, x + width / 2, y - height / 2, y + height / 2, z - depth / 2, z + depth / 2]);

    private static bool Slab(double origin, double direction, double min, double max, ref double near, ref double far)
    {
        // Parallel to the slab: inside or outside for the whole ray.
        if (Math.Abs(direction) < 1e-12) return origin >= min && origin <= max;
        var (a, b) = ((min - origin) / direction, (max - origin) / direction);
        if (a > b) (a, b) = (b, a);
        near = Math.Max(near, a);
        far = Math.Min(far, b);
        return near <= far;
    }
}
