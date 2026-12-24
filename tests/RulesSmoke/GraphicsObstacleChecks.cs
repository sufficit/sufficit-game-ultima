using System.Numerics;
using Sufficit.Graphics;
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

        var root = new Node { Translation = new(7, 2, 9), Rotation = turn, Scale = new(2) };
        root.AddChild(new Node { Mesh = mesh, Translation = new(0, .1f, 0) });
        List<double> placed = [], placedSteps = [];
        GraphicsObstacleShape.From(root).Append(placed, placedSteps, root.Translation, root.Rotation, root.Scale, 0, 0, 0);
        check("A placed object is measured once under its own transform",
            Math.Abs(placed[2] - .5) < 1e-5 && Math.Abs(placed[3] - 2.2) < 1e-5 && Math.Abs(placed[4] - 3) < 1e-5);
    }
}
