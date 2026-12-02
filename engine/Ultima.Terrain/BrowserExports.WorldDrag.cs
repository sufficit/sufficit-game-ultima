using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static double _dragMass, _dragCapacity;
    private static bool DragActive => _dragMass > 0;
    private static readonly double[] DragResult = new double[4];
    private static readonly double[] DragPose = [0, .38, -.40, -.43, .88, 0, .07, .44, 0, .12];

    [JSExport]
    internal static double[] GardenDragPose() => DragPose;

    [JSExport]
    internal static bool BeginGardenDrag(double mass, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double playerX, double playerZ)
    {
        var capacity = CarryCapacity();
        if (Carry.Active || !WorldDrag.CanGrip(mass, capacity) ||
            !WorldDrag.InReach(playerX - objectX, playerZ - objectZ, objectYaw, halfX, halfZ)) return false;
        (_dragMass, _dragCapacity) = (mass, capacity);
        _posture.CancelJumpInput();
        _movement.Stop();
        AuthoredLayers.Gestures.Reset();
        return true;
    }

    private static void EndGardenDrag()
    {
        if (!DragActive) return;
        _dragMass = 0;
        _movement.Stop();
    }

    /// <summary>Returns player delta X/Z, object base height, and yaw facing the load.</summary>
    [JSExport]
    internal static double[] MoveGardenDrag(double x, double y, double z, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double height, double bottom, double fx, double fz, double inputX, double inputZ,
        double delta, bool tunnels, double[] obstacles)
    {
        Array.Clear(DragResult);
        DragResult[2] = bottom;
        var awayX = x - objectX;
        var awayZ = z - objectZ;
        var length = double.Hypot(awayX, awayZ);
        var yaw = Math.Atan2(-awayX, -awayZ);
        DragResult[3] = yaw;
        if (!DragActive || length < .01) return DragResult;
        awayX /= length;
        awayZ /= length;
        (fx, fz) = PlayerForward(fx, fz);
        var input = WorldDrag.PullInput(awayX, awayZ, fx, fz, inputX, inputZ);
        if (input <= 0) return StopDragMove();

        double Floor(double px, double pz) => tunnels ? _volumes.Floor(px, pz, bottom, _kneeHeight) : _surface.Height(px, pz);
        double Support(double px, double pz) => WorldDrag.Support(px, pz, objectYaw, halfX, halfZ, Floor);
        var floor = Floor(objectX, objectZ);
        var previousSupport = Support(objectX, objectZ);
        var grade = (Support(objectX + awayX * WorldDrag.SlopeProbe, objectZ + awayZ * WorldDrag.SlopeProbe) - previousSupport) / WorldDrag.SlopeProbe;
        var speed = WorldDrag.Speed(_dragMass, _dragCapacity, WorldDrag.Friction(_palette.MaterialIndex(objectX, floor, objectZ)), grade);
        if (!(speed > 0)) return StopDragMove();

        var scale = _movement.SpeedScale;
        _movement.SpeedScale = Math.Min(scale, speed / _movement.WalkingSpeed);
        var (nextX, nextZ, _, _) = _movement.Advance(x, _posture.FeetAt(y), z, yaw, awayX, awayZ, 0, input, 0, 0,
            false, delta, _surface, _volumes, tunnels, aimYaw: yaw);
        _movement.SpeedScale = scale;
        var dx = nextX - x;
        var dz = nextZ - z;
        if (dx * awayX + dz * awayZ <= 0 || Math.Abs(dx * awayZ - dz * awayX) > .001) return StopDragMove();
        var nx = objectX + dx;
        var nz = objectZ + dz;
        // Preserve the model's initial seating in the soil; prevent jumps over ledges.
        var baseY = bottom + Support(nx, nz) - previousSupport;
        if (!double.IsFinite(baseY) || Math.Abs(baseY - bottom) > .075 ||
            !WorldDrag.Clear(objectX, objectZ, nx, nz, baseY, baseY + height, objectYaw, halfX, halfZ, obstacles))
            return StopDragMove();
        DragResult[0] = dx;
        DragResult[1] = dz;
        DragResult[2] = baseY;
        return DragResult;
    }

    private static double[] StopDragMove()
    {
        _movement.Stop();
        return DragResult;
    }
}
