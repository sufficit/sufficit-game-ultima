using System.Numerics;
using Sufficit.Graphics;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsFootprintChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var half = new Vector3(.08f, .05f, .15f);
        // Heading east in the engine: yaw 90 degrees, mirrored for the renderer.
        var east = Matrix4x4.CreateRotationY((float)(-Math.PI / 2)) * Matrix4x4.CreateTranslation(2, .05f, -3);
        var sole = GraphicsFootprints.Sole(east, half);
        check("A flat shoe touches the ground under its centre and keeps the engine's heading",
            Near(sole[0], 2) && Near(sole[1], 0) && Near(sole[2], 3) && Near(sole[3], 1) && Near(sole[4], 0));

        var steps = new WorldFootsteps(new Random(7));
        double[] Touch(double x) => steps.Touch(1, x, 0, 3, sole[3], sole[4], 0, 1, (px, _) => .1 * px, (_, _, _) => 1, (_, _) => (0, 0));
        Touch(0);
        var print = Touch(.6);
        var scene = new Scene();
        var prints = new GraphicsFootprints(scene);
        // What makes the renderer rebuild its part table: the nodes, their meshes and the material values.
        (Node, object?, object?, Vector4)[] Costly() => [.. scene.Nodes.Select(n =>
            (n, (object?)n.Mesh, (object?)n.Mesh!.Primitives[0].Material, n.Mesh.Primitives[0].Material!.BaseColorFactor))];
        Node Shown() => scene.Nodes.Single(n => n.Visible);
        var built = Costly();
        prints.Stamp(print);
        var node = Shown();
        var quad = node.Mesh!.Primitives[0];
        // Every drawn corner lands on the corner the engine computed, slope included.
        check("A print is drawn on the engine's four corners and faces up",
            Enumerable.Range(0, 4).All(i => Vector3.Distance(Vector3.Transform(quad.Positions[i], node.WorldMatrix),
                new((float)print[1 + i * 3], (float)print[2 + i * 3], -(float)print[3 + i * 3])) < 1e-4f) &&
            Vector3.TransformNormal(Vector3.UnitY, node.WorldMatrix).Y > .9f);

        var fresh = quad.Material!.BaseColorFactor.W;
        for (var i = 0; i < 8; i++) prints.Advance(1, 0);
        var older = Shown().Mesh!.Primitives[0].Material!.BaseColorFactor.W;
        for (var i = 0; i < 30; i++) prints.Advance(1, 0);
        check("A dry print fades and then leaves the scene",
            fresh > .5f && older < fresh && !scene.Nodes.Any(n => n.Visible) && prints.Visible == 0);
        for (var i = 0; i < GraphicsFootprints.Capacity + 5; i++) prints.Stamp(print);
        check("Old prints are reused and each shows one node",
            scene.Nodes.Count(n => n.Visible) == GraphicsFootprints.Capacity && prints.Visible == GraphicsFootprints.Capacity);
        prints.Advance(5, 0);
        check("Printing and fading never edit a node list, mesh or material, which would rebuild the whole frame", built.SequenceEqual(Costly()));
        prints.Show(false);
        check("Switching the prints off hides them all", !scene.Nodes.Any(n => n.Visible) && prints.Visible == 0);
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 1e-5;
}
