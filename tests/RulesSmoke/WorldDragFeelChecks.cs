using Ultima.Terrain;

// The effects of a pushed load follow its steps: one start, one hit per contact, and everything returns to rest.
internal static class WorldDragFeelChecks
{
    private const double Frame = 1d / 60;

    internal static void Run(Action<string, bool> check)
    {
        var feel = new WorldDragFeel();
        var first = feel.Advance(Frame, .01, false);
        var later = 0d;
        for (var i = 0; i < 60; i++) later += feel.Advance(Frame, .01, false);
        check("A load breaks loose once and then slides without shaking", first > 0 && later == 0 && feel.Starts == 1);
        check("The feel follows speed and distance", Math.Abs(feel.Speed - .6) < .01 && Math.Abs(feel.Distance - .61) < 1e-9);
        var puffs = 0;
        for (var i = 0; i < 60; i++) if (feel.RaisesDust(Frame)) puffs++;
        check($"A sliding load raises dust at a steady rate ({puffs}/s)", puffs is > 5 and < 11);
        var hit = feel.Advance(Frame, 0, true);
        var leaning = 0d;
        for (var i = 0; i < 120; i++) leaning += feel.Advance(Frame, 0, true);
        check("A load that hits a wall and leans on it hits once", hit > .4 && leaning == 0 && feel.Hits == 1 && feel.HitStrength is > .99 and <= 1);
        check("A load at rest raises no dust", !feel.RaisesDust(1));
        feel.Reset();
        check("A new grip starts from nothing", feel.Hits == 0 && feel.Starts == 0 && feel.Distance == 0 && feel.Speed == 0);

        var load = new PlayerDrag(.7, 1.5, .3, .5, 0, []);
        var direction = new WorldDrag.Point(.6, .8);
        var behind = true;
        for (var i = 0; i <= 20; i++)
        {
            var edge = WorldDragFeel.Edge(load, i / 20d, direction);
            var local = edge.Rotate(-load.Yaw);
            var outline = Math.Max(Math.Abs(local.X) / 1.5, Math.Abs(local.Z) / .3);
            behind &= edge.X * direction.X + edge.Z * direction.Z <= 1e-9 && Math.Abs(outline - 1) < 1e-9;
        }
        check("Dust rises from the edge the load leaves behind", behind);

        Follows(check);
        ShakesTheView(check);

        var shake = new CameraShake();
        shake.Add(.7);
        shake.Add(.7);
        var most = 0d;
        var frames = 0;
        for (; shake.Trauma > 0 && frames < 600; frames++)
        {
            shake.Advance(Frame);
            most = Math.Max(most, Math.Max(Math.Abs(shake.Right), Math.Abs(shake.Up)));
        }
        check($"The camera shake is bounded and ends at rest ({frames} frames)",
            most is > .3 and <= 1 && frames < 45 && shake.Right == 0 && shake.Up == 0);
    }

    private static void ShakesTheView(Action<string, bool> check)
    {
        var shake = new CameraShake();
        check("A view at rest does not move", shake.Offset(5) == default);
        shake.Add(1);
        shake.Advance(Frame);
        var (right, up) = shake.Offset(5);
        check("The shake moves the view by a share of the camera distance",
            right != 0 && up != 0 && Math.Abs(right - shake.Right * .1) < 1e-12 && Math.Abs(up - shake.Up * .07) < 1e-12);
        check("A very near or very far camera keeps the shake in bounds",
            shake.Offset(.1) == shake.Offset(1) && shake.Offset(90) == shake.Offset(12));
        var across = true;
        for (var alpha = -3d; alpha <= 3; alpha += .5)
        {
            var (x, y, z) = shake.Shift(alpha, 5);
            across &= Math.Abs(x * Math.Cos(alpha) + z * Math.Sin(alpha)) < 1e-12 && y == up
                && Math.Abs(z * Math.Cos(alpha) - x * Math.Sin(alpha) - right) < 1e-12;
        }
        check("The shake moves the view across its line of sight, never along it", across);
        check("A view at rest has no shift", new CameraShake().Shift(1, 5) is (0, 0, 0));
    }

    // A load pushed east by a player who stands one metre west of it.
    private static void Follows(Action<string, bool> check)
    {
        var body = new PlayerSimulation();
        var load = new PlayerDrag(0, .5, .5, .5, 0, new double[8]);
        load.Follow(1, 0, 0);
        var feel = new WorldDragFeel();
        var push = new double[18];
        (push[0], push[4]) = (.01, .01);
        WorldDragFeel.Effect Push(bool dust)
        {
            load.Take(body, push);
            return feel.Follow(load, load.X - 1, load.Z, Frame, false, dust);
        }
        check("Nothing dragged has no effect", feel.Follow(null, 0, 0, Frame, true, true) == default);
        check("The first push of a grip shakes the view", Push(true).Trauma > 0 && feel.Starts == 1);
        var (puffs, bursts, along) = (0, 0, true);
        for (var i = 0; i < 60; i++)
        {
            var effect = Push(true);
            if (effect.Burst) bursts++;
            if (!effect.Dust) continue;
            puffs++;
            along &= effect.Direction.X > 0 && effect.Direction.Z == 0;
        }
        check($"A pushed load raises dust along its travel ({puffs}/s)", puffs is > 5 and < 11 && bursts == 0 && along);
        var silent = true;
        for (var i = 0; i < 60; i++) silent &= !Push(false).Dust;
        check("A view without dust gets none", silent);
        load.Stay(body);
        var hit = feel.Follow(load, load.X - 1, load.Z, Frame, true, true);
        check("A hit raises a burst away from the player", hit is { Dust: true, Burst: true, Trauma: > .4 } && Math.Abs(hit.Direction.X - 1) < 1e-9);
        feel.Follow(null, 0, 0, Frame, false, true);
        load.Follow(9, 0, 9);
        var again = feel.Follow(load, 8, 9, Frame, false, true);
        check("A new grip forgets the last one", again == default && feel.Hits == 0 && feel.Distance == 0);
    }
}
