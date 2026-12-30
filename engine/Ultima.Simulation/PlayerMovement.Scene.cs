namespace Ultima.Terrain;

internal sealed partial class PlayerMovement
{
    private double _minX = -WorldBounds.Half, _maxX = WorldBounds.Half, _minZ = -WorldBounds.Half, _maxZ = WorldBounds.Half;
    private Box[] _solidBoxes = [];

    internal void SetSceneBounds(ReadOnlySpan<double> bounds)
    {
        if (bounds.Length != 4) return;
        (_minX, _maxX, _minZ, _maxZ) =
            (bounds[0] + _radius, bounds[1] - _radius, bounds[2] + _radius, bounds[3] - _radius);
    }

    internal (double X, double Z) ClampPosition(double x, double z) =>
        (Math.Clamp(x, _minX, _maxX), Math.Clamp(z, _minZ, _maxZ));

    internal void SetSolidBoxes(ReadOnlySpan<double> values, int stepSurfaceCount = int.MaxValue)
    {
        _solidBoxes = new Box[values.Length / 6];
        for (var i = 0; i < _solidBoxes.Length; i++)
        {
            var offset = i * 6;
            _solidBoxes[i] = new Box(values[offset], values[offset + 1], values[offset + 2],
                values[offset + 3], values[offset + 4], values[offset + 5], i < stepSurfaceCount);
        }
    }

    internal void CommitGripTravel(double x, double y, double z, double dx, double dz, double delta)
    {
        characters?.Set(PlayerCharacterSpace.Player, x + dx, y, z + dz);
        if (delta > 0) SetGroundTravel(dx / delta, dz / delta, delta, freeTurn: false);
    }

    internal bool CanFollowGrip(double x, double y, double z, double nx, double nz, double ground, TerrainVolumes volumes, bool tunnels)
    {
        var allowed = ResolveMove(x, y, z, nx - x, nz - z, ground, volumes, tunnels);
        if (double.Hypot(allowed.X - nx, allowed.Z - nz) > .00001) return false;
        return characters?.Move(PlayerCharacterSpace.Player, x, y, z, nx, nz).Blocked != true;
    }

    internal bool CanOccupyScenePosition(double x, double z, double ground)
    {
        if (x < _minX || x > _maxX || z < _minZ || z > _maxZ) return false;
        foreach (var box in _solidBoxes)
        {
            if (BlocksWalking(box, ground + footGap, ground) &&
                x > box.MinX - _radius && x < box.MaxX + _radius &&
                z > box.MinZ - _radius && z < box.MaxZ + _radius)
                return false;
        }
        return true;
    }

    private bool BlocksWalking(Box box, double y, double ground) =>
        TouchesHeight(y, box.MinY, box.MaxY) && (!box.StepSurface || !CanStep(box.MinY, box.MaxY, ground));

    private (double Time, double X, double Z)? FirstBoxContact(
        double x, double y, double z, double dx, double dz, double ground, double best)
    {
        (double Time, double X, double Z)? hit = null;
        foreach (var box in _solidBoxes)
        {
            if (!BlocksWalking(box, y, ground)) continue;
            var (minX, maxX, minZ, maxZ) =
                (box.MinX - _radius, box.MaxX + _radius, box.MinZ - _radius, box.MaxZ + _radius);
            if (!ClipAxis(x, dx, minX, maxX, out var enterX, out var exitX) ||
                !ClipAxis(z, dz, minZ, maxZ, out var enterZ, out var exitZ)) continue;

            var enter = Math.Max(enterX, enterZ);
            if (enter >= best || enter < 0 || enter >= Math.Min(exitX, exitZ)) continue;

            best = enter;
            hit = enterX >= enterZ ? (enter, -Math.Sign(dx), 0) : (enter, 0, -Math.Sign(dz));
        }
        return hit;
    }

    private static bool ClipAxis(double position, double delta, double min, double max,
        out double enter, out double exit)
    {
        if (Math.Abs(delta) < 1e-9)
        {
            enter = double.NegativeInfinity;
            exit = double.PositiveInfinity;
            return position > min && position < max;
        }

        var first = (min - position) / delta;
        var second = (max - position) / delta;
        enter = Math.Min(first, second);
        exit = Math.Max(first, second);
        return true;
    }

    private readonly record struct Box(double MinX, double MaxX, double MinY, double MaxY, double MinZ, double MaxZ, bool StepSurface);

    // A visible top can catch a descent only when it was below the feet at
    // the start of the vertical step. Match the horizontal sweep envelope so
    // descending at an edge cannot put the body inside the side collider.
    internal double LandingSurface(double x, double z, double feet)
        => LandingAt(x, z, feet, _radius);

    internal double SoleLanding(double x, double z, double yaw, double height, double feet)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var radius = height * .024;
        var heel = LandingAt(x - sin * height * .06, z - cos * height * .06, feet, radius);
        var toe = LandingAt(x + sin * height * .075, z + cos * height * .075, feet, radius);
        return Math.Max(LandingAt(x, z, feet, radius), Math.Max(heel, toe));
    }

    private double LandingAt(double x, double z, double feet, double radius)
    {
        var support = double.NegativeInfinity;
        foreach (var box in _solidBoxes)
        {
            var top = box.MaxY + footGap;
            if (box.StepSurface && top <= feet + .001 &&
                x >= box.MinX - radius && x <= box.MaxX + radius && z >= box.MinZ - radius && z <= box.MaxZ + radius)
                support = Math.Max(support, top);
        }
        return support;
    }

    internal double JumpCeiling(double x, double z, double feet)
    {
        var ceiling = double.PositiveInfinity;
        foreach (var box in _solidBoxes)
        {
            if (box.MinY >= feet + _standingHeight - .001 && x + _radius > box.MinX && x - _radius < box.MaxX &&
                z + _radius > box.MinZ && z - _radius < box.MaxZ)
                ceiling = Math.Min(ceiling, box.MinY - _standingHeight);
        }
        return ceiling;
    }
}
