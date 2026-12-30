using Ultima.Terrain;

// The player's camera without a renderer: where the eye and the target end up in each view, and what blocks them.
internal static class PlayerCameraRigChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var body = new PlayerSimulation { X = 3, Z = 4 };
        var rules = new PlayerCamera();
        var frame = new double[12];
        var rig = new PlayerCameraRig { DragX = 5, Wheel = 0 };
        check("A camera that was never solved looks ahead", rig is { ForwardX: 0, ForwardZ: 1 });
        check("Outdoors the zoom goes to the general limit", Near(PlayerCameraRig.ZoomLimit(null), PlayerCameraRig.MaxZoom));
        check("In a room the zoom goes half as far again as the room's camera", Near(PlayerCameraRig.ZoomLimit(6), 9));
        check("A small room still leaves some zoom", Near(PlayerCameraRig.ZoomLimit(1), 3.8));
        check("The orbit camera focuses on the player", rig.FocusesSubject(false));

        void Solve(PlayerCameraReach reach)
        {
            rules.Advance(frame, rig.Alpha, rig.Beta, rig.Radius, PlayerCameraRig.MaxZoom, 1d / 60, false, 0, 0, rig.DragX, rig.DragY, rig.Wheel, 2);
            rig.Take(frame, 2);
            rig.Solve(body, 1.6, reach);
        }
        Solve(Free);
        check("The look input is spent by one frame",
            rig is { DragX: 0, DragY: 0, Wheel: 0 } && Near(rig.Alpha, PlayerCameraRig.DefaultAlpha - .05));
        rig.Reset();
        Solve(Free);
        check("The orbit camera sits behind the body and looks at its middle",
            Near(rig.TargetX, 3) && Near(rig.TargetY, 2.875) && Near(rig.TargetZ, 4) && Near(rig.EyeX, 3) && rig.EyeZ < 4 &&
            rig.EyeY > rig.TargetY && Near(rig.Distance, 7.5) && Near(EyeDistance(rig), 7.5) && rig.ShowsBody);
        check("The player walks away from the orbit camera", Near(rig.ForwardX, 0) && rig.ForwardZ > 1);
        Solve((_, _, _, _, _, _, _) => 2);
        check("What blocks the orbit camera brings it nearer", Near(rig.Distance, 2) && Near(EyeDistance(rig), 2));
        Solve((_, _, _, _, _, _, _) => 0);
        check("A blocked orbit camera keeps its minimum distance", Near(rig.Distance, PlayerCameraTrace.MinimumDistance));

        rig.View = rules.Cycle(0);
        var asked = false;
        Solve((_, _, _, _, _, _, length) => { asked = true; return length; });
        check("The first person eye is at the body's eye height, hides the body and asks for no reach",
            rig.View == PlayerCameraView.FirstPerson && !asked && !rig.ShowsBody && Near(rig.EyeX, 3) && Near(rig.EyeY, 3.63) &&
            Near(rig.EyeZ, 4) && Near(rig.ForwardX, 0) && Near(rig.ForwardZ, 1));
        check("The first person view has no subject to focus on", !rig.FocusesSubject(false));
        check("A fixed target is always a subject", rig.FocusesSubject(true));

        rig.View = rules.Cycle(0);
        Solve(Free);
        var open = EyeDistance(rig);
        check("The close camera stays behind the shoulder and shows the body",
            rig.View == PlayerCameraView.Close && open > 1.5 && rig.ShowsBody && rig.ForwardZ > 0);
        Solve((_, _, _, _, _, _, _) => .3);
        check("A close camera pushed into the body hides it", Near(EyeDistance(rig), .3) && !rig.ShowsBody);
        check("The orbit of a close view leads from the target back to the eye", OrbitReachesEye(rig) && Near(rig.NearPlane, .04));

        rig.Reset();
        Solve((_, _, _, _, _, _, _) => 2);
        var orbit = rig.Orbit();
        check("The orbit view keeps its own angles at the shortened distance",
            Near(orbit.Alpha, rig.Alpha) && Near(orbit.Beta, rig.Beta) && Near(orbit.Radius, 2) && Near(rig.NearPlane, .06));
    }

    private static bool OrbitReachesEye(PlayerCameraRig rig)
    {
        var (alpha, beta, radius) = rig.Orbit();
        return Near(rig.TargetX + radius * Math.Sin(beta) * Math.Cos(alpha), rig.EyeX) &&
            Near(rig.TargetY + radius * Math.Cos(beta), rig.EyeY) &&
            Near(rig.TargetZ + radius * Math.Sin(beta) * Math.Sin(alpha), rig.EyeZ);
    }

    private static double Free(double x, double y, double z, double offsetX, double offsetY, double offsetZ, double length) => length;

    private static bool Near(double value, double expected) => Math.Abs(value - expected) < 1e-9;

    private static double EyeDistance(PlayerCameraRig rig)
        => double.Hypot(double.Hypot(rig.EyeX - rig.TargetX, rig.EyeY - rig.TargetY), rig.EyeZ - rig.TargetZ);
}
