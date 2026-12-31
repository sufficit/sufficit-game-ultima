using System.Numerics;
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

        var paired = new PlayerCarry(.2, .1, height, bottom);
        paired.Advance(lift, 5);
        paired.CloseHands(new(-.19f, 1.4f, 0), new(.19f, 1.4f, 0), new(-.12f, 1, .385f), new(.12f, 1, .385f), 0);
        paired.Take(0, 0, 0, 0);
        paired.Hold(new(-.12f, 1, .4f), new(.12f, 1, .4f), 0);
        check("Two measured palms close evenly and hold the object at their middle",
            paired.Closure[0] != 0 && Math.Abs(paired.Closure[0] + paired.Closure[1]) < 1e-6 &&
            Math.Abs(paired.X) < 1e-6 && Math.Abs(paired.Z - .4) < 1e-6);

        var load = new PlayerDrag(0, .3, .3, 1, 0, new double[WorldCarry.PoseLength]);
        load.Follow(1.00049, .20051, -2.00049);
        var near = load.PalmGoal(new(.2f, 1.4f, 0), new(0, 1.4f, 0), null);
        var chosen = load.PalmGoal(new(.2f, 1.4f, 0), new(0, 1.4f, 0), new Vector3(1, .8f, .5f));
        check("The palms ask for a comfortable height, or keep their width around the chosen point",
            Math.Abs(near.Y - .95051) < 1e-5 && near.X == .2f && Vector3.Distance(chosen, new(1.2f, .8f, .5f)) < 1e-5f);
        var gripped = new PlayerDrag(0, .3, .3, 1, 0, new double[WorldCarry.PoseLength]);
        var place = new WorldLoadPlace(new(1, .2f, -2), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2), new(2, 1, .5f));
        var query = gripped.PalmQuery(new(-.2f, 1.4f, 0), new(.2f, 1.4f, 0), new Vector3(1, .8f, -1.5f), place);
        double[] wanted = [-.25, .6, -.4, -.25, .6, .4, 2, 1, .5];
        check("The palms ask for their points in the space of a turned and scaled load",
            query.Length == wanted.Length && query.Zip(wanted).All(pair => Math.Abs(pair.First - pair.Second) < 1e-5) &&
            Near(gripped.X, 1) && Near(gripped.Z, -2));
        check("A point of the load goes back to where the palm asked",
            Vector3.Distance(place.World(new((float)query[0], (float)query[1], (float)query[2])), new(.8f, .8f, -1.5f)) < 1e-5f);
        check("The palms look for a surface once per grip", !gripped.PalmsSought && !gripped.PalmsRest);
        gripped.RestPalms([]);
        check("Without a surface the arms are left alone", gripped.PalmsSought && !gripped.PalmsRest);
        gripped.RestPalms([-.25, .6, -.4, double.NaN, .6, .4]);
        check("One palm without a surface leaves both arms alone", !gripped.PalmsRest && gripped.Palms[0] == 0);
        gripped.RestPalms([-.25, .6, -.4, -.25, .6, .4]);
        check("The palms follow the load where it stands",
            gripped.PalmsRest && Vector3.Distance(gripped.PalmAt(0, place), new(.8f, .8f, -1.5f)) < 1e-5f &&
            Vector3.Distance(gripped.PalmAt(1, place with { Translation = new(2, .2f, -2) }), new(2.2f, .8f, -1.5f)) < 1e-5f);
        load.Settle();
        check("A released load rests in whole millimetres", Near(load.X, 1) && Near(load.Y, .201) && Near(load.Z, -2));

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
