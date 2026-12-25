using Ultima.Terrain;

// The object in the player's hands from the reach to the ground, without a scene.
internal static class PlayerCarryChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;
        const double height = .5, bottom = -.1;
        var lift = new WorldCarry();
        var held = new PlayerCarry(.2, .1, height, bottom);
        lift.TryBegin(1, 1, 50);
        check("The object stays in its place while the arms reach", held.Advance(lift, .05) && !held.Ready && !held.Attached);

        while (!held.Ready && held.Advance(lift, 1d / 60)) { }
        held.Take(1, 0, 2, .5);
        var started = held.Pose[5];
        held.Hold(0, 1, .4, 0);
        check("The object leaves from where it stood, without a jump",
            held.Attached && !held.Ready && !held.Settled && started < .1 && double.Hypot(held.X - 1, held.Z - 2) < .2);

        for (var i = 0; i < 120; i++) held.Advance(lift, 1d / 60);
        held.Hold(0, 1, .4, 0);
        check("A complete lift keeps the object between the palms, facing the player's way",
            held.Settled && !held.Advance(lift, 1) && Near(held.X, 0) && Near(held.Z, .4) &&
            Near(held.Y, 1 - height * .28 - bottom) && Near(held.Yaw, 0));

        held.Close(0, .07, .385, 0, .19);
        held.Close(1, -.07, .385, 0, .19);
        check("Both shoulders close by the same angle on opposite sides",
            held.Closure[0] != 0 && Near(held.Closure[0], -held.Closure[1]));

        var site = WorldCarry.DropSite(0, 0, 0, .2, .1);
        check("A ledge or a solid keeps the object in the hands",
            !held.PutDown(site, 0, static (x, _) => x > 0 ? -1 : 0, []) &&
            !held.PutDown(site, 0, static (_, _) => 0, [-1, 1, 0, 1, 0, 1]) && Near(held.Z, .4));
        check("Level ground receives the object on its base, in whole millimetres",
            held.PutDown(site, 0, static (_, _) => .01234, []) && Near(held.X, 0) && Near(held.Z, .62) && Near(held.Y, .112));

        var deep = new PlayerCarry(.3, .4, height, bottom);
        lift.End();
        lift.TryBegin(1, 1, 50);
        deep.Advance(lift, 5);
        deep.Take(0, 0, 0, 0);
        deep.Hold(0, 1, 0, Math.PI / 2);
        check("A deep object clears the chest and is held across its narrow side",
            Near(deep.X, .08) && Near(deep.Z, 0) && Near(Math.Abs(deep.Yaw), Math.PI));
    }
}
