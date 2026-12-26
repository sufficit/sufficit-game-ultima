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
}
