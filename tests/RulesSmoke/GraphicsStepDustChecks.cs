using System.Numerics;
using Sufficit.Graphics;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsStepDustChecks
{
    internal static void Run(Action<string, bool> check)
    {
        double[] Step(double rain)
        {
            var steps = new WorldFootsteps(new Random(7));
            double[] Touch(double x) => steps.Touch(1, x, 0, 3, 1, 0, 0, rain, (_, _) => 0, (_, _, _) => 1, (_, _) => (2, 0));
            Touch(0);
            return Touch(.6);
        }
        var dry = Step(0);
        check("A dry step answers dust after its print and a rainy one does not",
            dry.Length > 14 && dry.Length == 14 + (int)dry[13] * 6 && Step(1).Length == 14);

        var scene = new Scene();
        var dust = new GraphicsStepDust(scene, new Random(3));
        (Node, object?, Vector4)[] Costly() => [.. scene.Nodes.Select(n =>
            (n, (object?)n.Mesh, n.Mesh!.Primitives[0].Material!.BaseColorFactor))];
        var built = Costly();
        // One particle at engine (1, 0, 3), blown to the engine's north.
        dust.Kick([1, 0, 3, 0, .2, 1]);
        const float alpha = .7f, beta = 1.1f;
        dust.Advance(.05, alpha, beta);
        var node = scene.Nodes.Single(n => n.Visible);
        var eye = new Vector3(MathF.Sin(beta) * MathF.Cos(alpha), MathF.Cos(beta), MathF.Sin(beta) * MathF.Sin(alpha));
        check("A puff follows its velocity, mirrored for the renderer",
            node.Translation.Z < -3.04f && node.Translation.Y > 0 && Math.Abs(node.Translation.X - 1) < 1e-5f);
        check("A puff faces the camera", Vector3.Dot(Vector3.Transform(Vector3.UnitZ, node.Rotation), eye) > .999f);
        for (var i = 0; i < 30; i++) dust.Advance(.05, alpha, beta);
        check("A puff leaves the scene within its life", dust.Visible == 0 && !scene.Nodes.Any(n => n.Visible));

        for (var i = 0; i < GraphicsStepDust.Capacity + 5; i++) dust.Kick([0, 0, 0, 0, .2, 0]);
        dust.Advance(.05, alpha, 0);
        check("Old puffs are reused and each shows one node", scene.Nodes.Count(n => n.Visible) == GraphicsStepDust.Capacity);
        check("Dust never edits a node list, mesh or material", built.SequenceEqual(Costly()));
        dust.Clear();
        check("Clearing the dust hides it all", dust.Visible == 0 && !scene.Nodes.Any(n => n.Visible));

        // The opacity of a fresh puff without variation: .36 of the intensity, less its short age.
        float Opacity(double intensity)
        {
            dust.Clear();
            dust.Configure(intensity, 0);
            dust.Kick([0, 0, 0, 0, .2, 0]);
            dust.Advance(.001, alpha, beta);
            return scene.Nodes.Single(n => n.Visible).Mesh!.Primitives[0].Material!.BaseColorFactor.W;
        }
        check("The dust intensity sets how opaque a puff is",
            Math.Abs(Opacity(1) - .36f) < 1e-4f && Math.Abs(Opacity(.5) - .18f) < 1e-4f);
        for (var i = 0; i < 13; i++) dust.Advance(.05, alpha, beta);
        var before = dust.Visible;
        dust.Advance(.06, alpha, beta);
        check("Without variation every puff lives .7 seconds", before == 1 && dust.Visible == 0);
        dust.Kick([0, 0, 0, 0, .2, 0]);
        dust.Configure(0, .65);
        dust.Advance(.05, alpha, beta);
        check("Turning the dust off lets the puffs in the air fade", dust.Visible == 1);
    }
}
