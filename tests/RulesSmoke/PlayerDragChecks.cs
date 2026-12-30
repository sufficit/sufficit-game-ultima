using Ultima.Terrain;

// The dragged object without a renderer: how one answer of the drag solver moves the player and the object.
internal static class PlayerDragChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var body = new PlayerSimulation { X = 1, Z = 2, Yaw = .5 };
        var drag = new PlayerDrag(.2, .5, .4, .8, -.1, new double[10]);
        drag.Follow(1, 3, 3);

        check("Solids are looked for past the object's corners, whatever way it faces",
            Math.Abs(drag.Reach - 1) < 1e-9 && drag.Reach > double.Hypot(drag.HalfX, drag.HalfZ));

        // A blocked load: the player faces it, the arms brace and nothing moves.
        var frame = new double[18];
        (frame[2], frame[3], frame[7], frame[10]) = (2.9, .7, .56, .14);
        var step = drag.Take(body, frame);
        check("A blocked load turns the player and moves nothing",
            step[0] == 1 && step[1] == 2 && step[2] == .7 && step[3] == 0 && drag.Pose[1] == .56 && drag.Pose[7] == .14 &&
            drag is { X: 1, Y: 3, Z: 3, Yaw: .2, Moved: false, Pulled: false, Slid: false });

        // Walking along the held face.
        (frame[0], frame[1], frame[11], frame[12], frame[17]) = (.03, .04, 1, .6, .7);
        step = drag.Take(body, frame);
        check("Walking along the held face leaves the object in place",
            Math.Abs(step[0] - 1.03) < 1e-9 && Math.Abs(step[1] - 2.04) < 1e-9 && Math.Abs(step[3] - .05) < 1e-9 &&
            drag is { X: 1, Y: 3, Z: 3, Moved: false, Pulled: false, Slid: true } &&
            drag.Palms[0] == .6 && drag.Palms[5] == .7);

        // Pushing uphill with a turn: the object's origin stays above its base by the same offset.
        (frame[2], frame[4], frame[5], frame[6], frame[11]) = (3.1, .02, .05, .1, 0);
        drag.Take(body, frame);
        check("A pushed object follows the solver's place, base height and turn",
            Math.Abs(drag.X - 1.02) < 1e-9 && Math.Abs(drag.Y - 3.2) < 1e-9 && Math.Abs(drag.Z - 3.05) < 1e-9 &&
            Math.Abs(drag.Yaw - .3) < 1e-9 && drag is { Moved: true, Pulled: true, Slid: false });

        step = drag.Stay(body);
        check("A paused drag keeps the player still and remembers the object moved",
            step[0] == 1 && step[1] == 2 && step[2] == .5 && step[3] == 0 && drag is { Moved: true, Pulled: false });

        check("A player with footing moves the held object", drag.Holds(body, true) && !drag.Released);
        body.Frozen = true;
        check("A frozen player keeps the grip without moving", !drag.Holds(body, false) && drag is { Released: false, Pulled: false });
        body.Frozen = false;
        check("A player who loses the footing lets the object go", !drag.Holds(body, false) && drag is { Released: true, Pulled: false });
    }
}
