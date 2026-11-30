using Ultima.Terrain;

// Walking pelvis easing: only a swinging leg's reach is eased, and only on level supports.
internal static class PlayerSwingEaseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ease = new PlayerSwingEase();
        ease.Remember(-.02, 0);
        var (floor, ceiling) = ease.Limits(0, 1d / 60, 0, 0);
        var slope = ease.Limits(0, 1d / 60, 0, .02);
        check("Level supports bound the pelvis drop and rise per frame; uneven supports keep the immediate solve",
            Math.Abs(floor - (-.02 - PlayerSwingEase.DropSpeed / 60)) < 1e-12 &&
            Math.Abs(ceiling - (-.02 + PlayerSwingEase.RiseSpeed / 60)) < 1e-12 &&
            double.IsNegativeInfinity(slope.Floor) && double.IsPositiveInfinity(slope.Ceiling));

        // The leading foot reaches far ahead. In swing it may not drop the pelvis below the floor;
        // once planted (lift 0) it lowers the pelvis at once so the foot stays on the ground.
        Span<double> legs = stackalloc double[9];
        PlayerPose.SolveLegs(legs, 0, 0, 1d / 60, .03, .9, .41, .1, .40, .01, 0, false, -.1, 0, 0, false,
            tibiaLength: .42, swingFloor: -.03);
        var swinging = legs[0];
        PlayerPose.SolveLegs(legs, 0, 0, 1d / 60, .03, .9, .41, .1, .40, 0, 0, false, -.1, 0, 0, false,
            tibiaLength: .42, swingFloor: -.03);
        var planted = legs[0];
        PlayerPose.SolveLegs(legs, 0, 0, 1d / 60, .03, .9, .41, .1, 0, 0, 0, false, 0, 0, 0, false,
            tibiaLength: .42, ceiling: -.01);
        check("A swinging leg is eased, a planted leg is not, and the ceiling holds the pelvis down",
            Math.Abs(swinging - -.03) < 1e-12 && planted < swinging - .01 && legs[0] == -.01);
    }
}
