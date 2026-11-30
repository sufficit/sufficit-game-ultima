using Ultima.Terrain;

internal static partial class PlayerCameraTraceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface();
        var ground = new TerrainVisibleGround(surface);
        var probe = (x: 3.3, z: -5.7);
        var field = surface.Height(probe.x, probe.z);
        check("Without a registered mesh the drawn ground is the height field", ground.Height(probe.x, probe.z) == field);

        ground.Remember(0, 0, TerrainMesh.Build(surface, 0, 0));
        var step = (double)TerrainSurface.Step;
        var vertex = ground.Height(2 * step, 3 * step);
        var drawn = ground.Height(probe.x, probe.z);
        check("The drawn ground meets the height field at grid vertices and stays close between them",
            Math.Abs(vertex - surface.Height(2 * step, 3 * step)) < 1e-5 && Math.Abs(drawn - field) < .05);

        surface.AddDig(probe.x, probe.z);
        var refined = new TerrainVisibleGround(surface);
        refined.Remember(0, 0, TerrainMesh.Build(surface, 0, 0));
        check("A refined chunk answers from its own triangles around a dig",
            Math.Abs(refined.Height(probe.x, probe.z) - surface.Height(probe.x, probe.z)) < .03);
        ground.Forget(0, 0);
        check("A forgotten chunk falls back to the height field",
            ground.Height(probe.x, probe.z) == surface.Height(probe.x, probe.z));

        var Flat = new FlatGround();
        var open = PlayerCameraTrace.Limit(0, 2, 0, 0, 0, 1, 6, 6, [], Flat);
        var (sin, cos) = (Math.Sin(-.5), Math.Cos(-.5));
        var down = PlayerCameraTrace.Limit(0, 1, 0, 0, sin, cos, 6, 6, [], Flat);
        var wall = PlayerCameraTrace.Limit(0, 2, 0, 0, 0, 1, 6, 2.5, [], Flat);
        var tunnel = PlayerCameraTrace.Limit(0, 2, 0, 0, 0, 1, 6, 6, [1, 1, 2], Flat);
        check("A clear ray keeps the full camera distance", open == 6);
        check("A ray into the ground stops a clearance short of the first blocked sample",
            Math.Abs(down - (1.75 - PlayerCameraTrace.Clearance)) < 1e-9);
        check("A mesh hit or a closed tunnel sample shortens the camera by the clearance",
            Math.Abs(wall - (2.5 - PlayerCameraTrace.Clearance)) < 1e-9 &&
            Math.Abs(tunnel - (.75 - PlayerCameraTrace.Clearance)) < 1e-9);
        check("A blocked ray keeps a minimum camera distance",
            PlayerCameraTrace.Limit(0, 0, 0, 0, 0, 1, 6, 6, [], Flat) == PlayerCameraTrace.MinimumDistance);

        check("The first-person eye lowers with prone and sitting weights down to its floor",
            PlayerCameraTrace.EyeOffset(1.64, 0, 0) == 1.64 &&
            Math.Abs(PlayerCameraTrace.EyeOffset(1.64, 0, 1) - 1.04) < 1e-12 &&
            PlayerCameraTrace.EyeOffset(1.64, 1, 1) == PlayerCameraTrace.LowestEye);
        check("The first-person yaw faces away from the orbit camera",
            Math.Abs(PlayerCameraTrace.FirstPersonYaw(0) + Math.PI / 2) < 1e-12);
    }
}
