using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsObstacleChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A flat-topped log 2 m long on X, 0.5 m wide and 0.4 m tall, resting on its base.
        var primitive = new MeshPrimitive
        {
            Positions = [new(-1, 0, -.25f), new(1, 0, -.25f), new(1, 0, .25f), new(-1, 0, .25f),
                new(-1, .4f, -.25f), new(1, .4f, -.25f), new(1, .4f, .25f), new(-1, .4f, .25f)],
            Indices = [0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6],
        };
        var mesh = new Mesh();
        mesh.Primitives.Add(primitive);
        var shape = GraphicsObstacleShape.From(mesh);
        List<double> colliders = [], steps = [];
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)(-Math.PI / 2));
        var blocks = shape.Append(colliders, steps, new(3, 1, -5), turn, Vector3.One, 0, 0, 4);
        var expected = WorldObstacleRules.Circles(3, 5, Math.PI / 2, 1, .25, 1, 1.4, 0);
        check("A drawn log blocks along its turned length in engine coordinates",
            blocks && colliders.Count == expected.Length * 2 &&
            Enumerable.Range(0, expected.Length / 3).All(i =>
                Math.Abs(colliders[i * 6] - expected[i * 3]) < 1e-5 && Math.Abs(colliders[i * 6 + 1] - expected[i * 3 + 1]) < 1e-5 &&
                Math.Abs(colliders[i * 6 + 3] - 1) < 1e-5 && Math.Abs(colliders[i * 6 + 4] - 1.4) < 1e-5 && colliders[i * 6 + 5] == 4));

        var surfaces = new PlayerStepSurfaces();
        surfaces.Set([.. steps]);
        double Top(double x, double z) => surfaces.At(x, z, 1, double.NaN, 1.75, .5, (_, _, _) => true);
        check("The feet find the top of a low log only where it is drawn",
            Math.Abs(Top(3, 5.9) - 1.4) < 1e-5 && Top(3.9, 5) == 1);

        List<double> tallColliders = [], tallSteps = [];
        shape.Append(tallColliders, tallSteps, Vector3.Zero, Quaternion.Identity, new(2, 8, 2), .28, 0, 0);
        check("A tall object blocks as one scaled circle and uploads no steps",
            tallColliders.Count == 6 && Math.Abs(tallColliders[2] - .56) < 1e-6 && tallSteps.Count == 0);

        var movement = new PlayerMovement(1.75, .45, .03);
        movement.SetColliders([.. tallColliders]);
        var stopped = movement.Sweep(0, 0, -2, 0, 4, 0);
        var beside = movement.Sweep(1.5, 0, -2, 0, 4, 0);
        check("The player stops at a drawn trunk and walks past it with room",
            stopped.Z < -.5 && Math.Abs(beside.Z - 2) < 1e-6);

        // The turned log spans x 2.75 to 3.25 and renderer z -6 to -4, with its top at 1.4; doubled, the top is at 1.8.
        var down = shape.Hit(new(3, 3, -5.9f), -Vector3.UnitY, 10, new(3, 1, -5), turn, Vector3.One);
        var doubled = shape.Hit(new(3, 3, -5.9f), -Vector3.UnitY, 10, new(3, 1, -5), turn, new(2));
        var miss = shape.Hit(new(3.9f, 3, -5), -Vector3.UnitY, 10, new(3, 1, -5), turn, Vector3.One);
        var behind = shape.Hit(new(3, 3, -5.9f), Vector3.UnitY, 10, new(3, 1, -5), turn, Vector3.One);
        var beyond = shape.Hit(new(3, 3, -5.9f), -Vector3.UnitY, 1, new(3, 1, -5), turn, Vector3.One);
        check("The camera ray meets a turned and scaled log where it is drawn, in metres",
            Math.Abs(down - 1.6) < 1e-4 && Math.Abs(doubled - 1.2) < 1e-4);
        check("The camera ray ignores a log beside it, behind it or past its reach", miss == 10 && behind == 10 && beyond == 1);

        // Many small triangles against the same ones tested one at a time.
        var random = new Random(7);
        Vector3 Point(float size) => new Vector3(random.NextSingle() - .5f, random.NextSingle() - .5f, random.NextSingle() - .5f) * size;
        List<Vector3> soup = [];
        for (var i = 0; i < 1500; i++)
        {
            var center = Point(6);
            soup.AddRange([center + Point(.6f), center + Point(.6f), center + Point(.6f)]);
        }
        var whole = new ObstacleShape(soup);
        ObstacleShape[] single = [.. soup.Chunk(3).Select(triangle => new ObstacleShape([.. triangle]))];
        var hits = 0;
        var same = Enumerable.Range(0, 200).All(n =>
        {
            var from = Point(12);
            var along = n % 10 == 0 ? Vector3.UnitY : Vector3.Normalize(Point(4) - from);
            var expectedHit = single.Min(one => one.Hit(from, along, 9, new(1, 0, 2), turn, new(1.5f)));
            if (expectedHit < 9) hits++;
            return whole.Hit(from, along, 9, new(1, 0, 2), turn, new(1.5f)) == expectedHit;
        });
        check("The camera ray finds the same nearest triangle in a detailed object as testing every one", same && hits > 20);

        var obstacles = new PlayerObstacles();
        obstacles.Add("prop.log", shape, null, 0, new(3, 1, -5), turn, Vector3.One);
        obstacles.AddCameraBlocker(shape, new(20, 1, -5), turn, Vector3.One);
        check("The engine list gives one log's circles and steps, and its camera ray",
            obstacles.Count == 1 && obstacles.Colliders.Length == colliders.Count && obstacles.Steps.SequenceEqual(steps) &&
            Math.Abs(obstacles.CameraHit(new(3, 3, -5.9f), -Vector3.UnitY, 10) - down) < 1e-6);
        check("A roof stops the camera without blocking the player",
            Math.Abs(obstacles.CameraHit(new(20, 3, -5.9f), -Vector3.UnitY, 10) - 1.6) < 1e-4 &&
            obstacles.CameraHit(new(10, 3, -5), -Vector3.UnitY, 10) == 10);
        obstacles.Clear();
        check("A cleared list blocks neither the player nor the camera",
            obstacles.Count == 0 && obstacles.Colliders.Length == 0 && obstacles.Steps.Length == 0 &&
            obstacles.CameraHit(new(3, 3, -5.9f), -Vector3.UnitY, 10) == 10);

        var root = new Node { Translation = new(7, 2, 9), Rotation = turn, Scale = new(2) };
        root.AddChild(new Node { Mesh = mesh, Translation = new(0, .1f, 0) });
        List<double> placed = [], placedSteps = [];
        GraphicsObstacleShape.From(root).Append(placed, placedSteps, root.Translation, root.Rotation, root.Scale, 0, 0, 0);
        check("A placed object is measured once under its own transform",
            Math.Abs(placed[2] - .5) < 1e-5 && Math.Abs(placed[3] - 2.2) < 1e-5 && Math.Abs(placed[4] - 3) < 1e-5);

        // A 4 m trunk, a branch 1 to 1.1 m high reaching x = 1.5, another at 3 m on the other side and leaves in front.
        var tree = new Mesh();
        tree.Primitives.Add(Box(new(-.1f, 0, -.1f), new(.1f, 4, .1f)));
        tree.Primitives.Add(Box(new(.05f, 1, -.03f), new(1.5f, 1.1f, .03f)));
        tree.Primitives.Add(Box(new(-1.5f, 3, -.03f), new(-.05f, 3.1f, .03f)));
        var leaves = Box(new(-.5f, 0, 1), new(.5f, 2, 1.1f));
        leaves.Material = new Material { WindResponse = GraphicsFoliageWind.Leaves };
        tree.Primitives.Add(leaves);
        List<double> limbs = [], limbSteps = [];
        GraphicsObstacleShape.From(tree).Append(limbs, limbSteps, Vector3.Zero, Quaternion.Identity, Vector3.One, 0, .28, 3);
        var walker = new PlayerMovement(1.75, .45, .03);
        walker.SetColliders([.. limbs]);
        check("A low branch stops the player along its whole length",
            new[] { .6, .9, 1.2, 1.45 }.All(x => walker.Sweep(x, 0, -2, 0, 4, 0).Z < -.2));
        check("The player passes beyond the tip, under a high branch and over a low one",
            Math.Abs(walker.Sweep(1.9, 0, -2, 0, 4, 0).Z - 2) < 1e-6 && Math.Abs(walker.Sweep(-1, 0, -2, 0, 4, 0).Z - 2) < 1e-6 &&
            Math.Abs(walker.Sweep(1, 1.2, -2, 0, 4, 0).Z - 2) < 1e-6);
        check("Leaves add no circles and every limb circle keeps the tree's label",
            limbs.Count > 6 && Enumerable.Range(0, limbs.Count / 6).All(i => (int)limbs[i * 6 + 5] == 3 && Math.Abs(limbs[i * 6 + 1]) < .2));
        var (ahead, back, outward, inward) = (walker.Sweep(1, 0, 0, 0, 2, 0), walker.Sweep(1, 0, 0, 0, -2, 0),
            walker.Sweep(1, 0, 0, 2, 0, 0), walker.Sweep(1, 0, 0, -2, 0, 0));
        check("A player already inside a branch walks out and is still stopped by the trunk",
            Math.Abs(ahead.Z - 2) < 1e-6 && Math.Abs(back.Z + 2) < 1e-6 && Math.Abs(outward.X - 3) < 1e-6 && inward.X is > .5 and < .56);
        List<double> turnedLimbs = [];
        GraphicsObstacleShape.From(tree).Append(turnedLimbs, [], new(5, 0, -5), turn, Vector3.One, 0, .28, 0);
        var tip = Vector3.Transform(new(1.4f, 1, 0), turn) + new Vector3(5, 0, -5);
        check("Branches turn with their tree",
            Enumerable.Range(0, turnedLimbs.Count / 6).Any(i => double.Hypot(turnedLimbs[i * 6] - tip.X, turnedLimbs[i * 6 + 1] + tip.Z) < .15));
        RisingGround(tree, check);
    }

    // The branch hangs 1.9 m up: a 1.75 m player walks under it on level ground. A small mound lifts the head to the
    // branch only when the body is already below it, where the sweep of the step before saw nothing to stop at.
    private static void RisingGround(Mesh tree, Action<string, bool> check)
    {
        List<double> limbs = [];
        GraphicsObstacleShape.From(tree).Append(limbs, [], new(0, .9f, 0), Quaternion.Identity, Vector3.One, 0, .28, 0);
        var level = Walk(new TerrainSurface(flatHeight: 0), -2, 1);
        var mound = new TerrainSurface(flatHeight: 0);
        mound.SetEdits([0, 1, 0, .8, .132]);
        var stopped = Walk(mound, -2, 1);
        var returned = Walk(mound, stopped, -1);
        check("A player walks under a high branch on level ground", level > 1);
        check("Ground that rises under a branch does not let the player through it", stopped is > -.6 and < -.1);
        check("A player stopped under a branch walks back out", returned < -1);

        double Walk(TerrainSurface surface, double z, double key)
        {
            var movement = new PlayerMovement(1.75, .45, .03);
            movement.SetColliders([.. limbs]);
            var volumes = new TerrainVolumes(surface);
            var (x, yaw) = (1.0, 0.0);
            for (var frame = 0; frame < 120; frame++)
            {
                var pose = movement.Advance(x, surface.Height(x, z) + .03, z, yaw, 0, 1, 0, key, 0, 0, false, 1 / 60d,
                    surface, volumes, false);
                (x, z) = (pose.X, pose.Z);
                if (double.IsFinite(pose.Yaw)) yaw = pose.Yaw;
            }
            return z;
        }
    }

    private static MeshPrimitive Box(Vector3 min, Vector3 max) => new()
    {
        Positions = [min, new(max.X, min.Y, min.Z), new(max.X, min.Y, max.Z), new(min.X, min.Y, max.Z),
            new(min.X, max.Y, min.Z), new(max.X, max.Y, min.Z), max, new(min.X, max.Y, max.Z)],
        Indices = [0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6, 0, 5, 1, 0, 4, 5, 3, 2, 6, 3, 6, 7, 0, 3, 7, 0, 7, 4, 1, 5, 6, 1, 6, 2],
    };
}
