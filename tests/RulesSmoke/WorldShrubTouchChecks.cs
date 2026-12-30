using Ultima.Terrain;

// Which shrubs bend and which place each one takes are decided with no scene, page or graphics card.
internal static class WorldShrubTouchChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var set = new WorldScatterSet("bush:", "scenery.bush", [new(0, 0, 0), new(.4f, 0, 0), new(20, 0, 20)], [], []);
        var touch = new WorldShrubTouch(set, new(.5f, .35f, .5f), 1);
        double[] first = [-.1, 0, 0], far = [20, 0, 20.1];
        check("Shrubs nobody touched stand upright", touch.Bent == 0 && touch.CopyAt(0) == -1);

        touch.Advance(.05, first, _ => false);
        check("A touched shrub takes a place", touch.Bent == 1 && touch.CopyAt(0) == 0 && touch.Press(0).Pressure > 0);
        check("A further shrub stays upright while every place is taken", touch.CopyAt(1) == -1);
        var before = touch.Press(0).Pressure;
        touch.Advance(.05, first, _ => false);
        check("Staying in a shrub presses it further", touch.CopyAt(0) == 0 && touch.Press(0).Pressure > before);

        touch.Advance(.05, first, copy => copy == 0);
        check("A lifted shrub leaves its place to the next one", touch.Bent == 1 && touch.CopyAt(0) == 1);
        touch.Clear();
        check("Clearing stands every shrub up", touch.Bent == 0 && touch.CopyAt(0) == -1);

        touch.Advance(.05, far, _ => false);
        check("Only shrubs near a body bend", touch.CopyAt(0) == 2);
        for (var i = 0; i < 200; i++) touch.Advance(.05, [], _ => false);
        check("A shrub stands up when the body leaves", touch.Bent == 0);

        touch.Advance(.05, far, _ => false);
        set.Refresh((x, _, _, _) => x > 10);
        touch.Advance(.05, far, _ => false);
        check("A collected shrub leaves its place", touch.Bent == 0);

        var (x, z, height) = WorldShrubTouch.Branch(.3f, 0, (0, 0, 1, 0));
        check("A pressed branch moves away from the body and lowers", x > 0 && Math.Abs(z) < 1e-6f && height is > 0 and < 1);
        check("A branch out of reach stays as it is", WorldShrubTouch.Branch(.6f, 0, (0, 0, 1, 0)) == (0, 0, 1));
        check("A shrub without pressure keeps its shape", WorldShrubTouch.Branch(.3f, 0, (0, 0, 0, 0)) == (0, 0, 1));
        check("A shrub keeps part of its colour in the shade", WorldShrubTouch.ShadeFill == .14f);
        check("Six shrubs bend at once", WorldShrubTouch.Capacity == 6);

        var furthest = 0f;
        for (var i = -20; i <= 20; i++)
            for (var j = -20; j <= 20; j++)
            {
                var branch = WorldShrubTouch.Branch(i * .03f, j * .03f, (.1f, 0, 1, .5f));
                furthest = Math.Max(furthest, MathF.Sqrt(branch.X * branch.X + branch.Z * branch.Z));
            }
        check("No pushed branch leaves the room kept around a shrub", furthest > 0 && furthest <= WorldShrubTouch.Room);
    }
}
