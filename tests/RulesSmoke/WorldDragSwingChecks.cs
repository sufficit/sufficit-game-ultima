using Ultima.Terrain;

// A long log on flat ground: where the hands press decides whether it goes straight or turns around its weight.
internal static class WorldDragSwingChecks
{
    private const double HalfX = 1.5, HalfZ = .3;

    internal static void Run(Action<string, bool> check)
    {
        var center = Push(0, 20);
        var left = Push(-1.4, 20);
        var right = Push(1.4, 20);
        check($"A log pushed at its middle goes straight ({center.Yaw:0.000} rad)", center.Middle > .1 && Math.Abs(center.Yaw) < 1e-6);
        check($"A log pushed at its left end turns right: left {left.Left:0.00}, middle {left.Middle:0.00}, right {left.Right:0.00} m",
            left.Yaw > .05 && left.Left > 2 * left.Middle && left.Middle > 0 && left.Right < 0);
        check("Both ends answer alike", Math.Abs(left.Yaw + right.Yaw) < 1e-6 && Math.Abs(left.Middle - right.Middle) < 1e-6);
        check("The hands keep their point of the log", left.GripSlip < 1e-6 && right.GripSlip < 1e-6);
        // 120 kg, the most a 40 kg capacity can hold, on the dirt path: too much friction as a whole, less by an end.
        check("A log too heavy at its middle still moves by an end", Push(0, 120).Middle == 0 && Push(-1.4, 120).Left > .02);
        check("The gauge tells what the push does",
            center.Gauge[25] == 0 && double.IsNaN(center.Gauge[20]) && left.Gauge[25] == 1 && right.Gauge[25] == -1 &&
            left.Gauge[22] > .9 && left.Gauge[24] < 0 && left.Gauge[20] > 0 && right.Gauge[20] < 0);
    }

    private static (double Yaw, double Left, double Middle, double Right, double GripSlip, double[] Gauge) Push(double gripX, double mass)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);
        var palette = new TerrainPalette(surface);
        var movement = new PlayerMovement(1.75, .5, .03);
        var posture = new PlayerPosture();
        var held = new WorldDragSession();
        double x = gripX, z = -.8, loadX = 0, loadZ = 0, yaw = 0;
        if (!held.TryBegin(mass, 40, 0, 0, 0, x, z, 0, gripX, -HalfZ)) return default;
        var reach = z + HalfZ;
        double[] gauge = [];
        for (var i = 0; i < 20; i++)
        {
            var frame = held.Move(movement, posture, surface, volumes, palette, .5, x, 0, z, loadX, loadZ, yaw,
                HalfX, HalfZ, .5, 0, 0, 1, 0, 1, 1d / 60, false, []);
            (x, z, loadX, loadZ, yaw) = (x + frame[0], z + frame[1], loadX + frame[4], loadZ + frame[5], yaw + frame[6]);
            if (i > 0) continue;
            var load = new PlayerDrag(yaw, HalfX, HalfZ, .5, 0, []);
            load.Follow(loadX, 0, loadZ);
            gauge = [.. held.Gauge(load, x, z)];
        }
        var (sin, cos) = Math.SinCos(yaw);
        var player = (X: loadX + gripX * cos + (reach - HalfZ) * sin, Z: loadZ - gripX * sin + (reach - HalfZ) * cos);
        return (yaw, loadZ + HalfX * sin, loadZ, loadZ - HalfX * sin, double.Hypot(player.X - x, player.Z - z), gauge);
    }
}
