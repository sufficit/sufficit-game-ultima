using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Terrain.Graphics;

internal static class GraphicsGrassRootChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // The clump heights deliberately differ from the drawn slope.
        double[] samples = [1, -.5, 2, .12, .3, 1, 2, .7, 3, .10, 2, 1];
        static double Slope(double x, double z) => .34 * x - .21 * z;
        var node = GraphicsGrassTile.Build("slope", samples, new Material(), Slope);
        var blade = node.Mesh!.Primitives.Single();
        int[] roots = [0, 1, 7, 8, 12, 13, 17, 18, 24, 25, 29, 30];
        int[] tips = [6, 11, 16, 23, 28, 33];

        check("Graphics grass seats each root pair below its own rendered ground on a slope",
            roots.Chunk(2).All(pair =>
            {
                var center = (blade.Positions[pair[0]] + blade.Positions[pair[1]]) * .5f;
                return Math.Abs(center.Y - (Slope(center.X, -center.Z) - .012)) < .00001;
            }));
        var heights = blade.TexCoords[1];
        check("Graphics grass carries the height of each vertex above its own root",
            roots.All(i => Math.Abs(heights[i].X) < .00001f) && tips.All(i => heights[i].X > .05f));
        var gust = Deform(node, new Vector3(-3, 0, 5));
        check("Graphics wind leaves every grass root in place and bends the tips in the breeze",
            roots.All(i => Vector3.Distance(gust[i], blade.Positions[i]) < .00001f) &&
            tips.All(i => (gust[i] - blade.Positions[i]) is { X: < 0, Y: 0, Z: > 0 }));
        var still = Deform(node, Vector3.Zero);
        check("Graphics grass returns to its static shape in still air",
            still.Zip(blade.Positions).All(pair => Vector3.Distance(pair.First, pair.Second) < .00001f));

        Vector2[] atlas = [new(.1f, 1), new(.2f, .5f), new(.3f, 0)];
        var strip = new MeshPrimitive { Positions = [new(0, 0, 0), new(.04f, .4f, .01f), new(.02f, 1, .08f)],
            Indices = [0, 1, 2] };
        var template = GraphicsGrassTile.PrepareLawn(strip, atlas);
        var lawn = GraphicsGrassTile.BuildLawn("lawn", template, samples, new Material(), Slope);
        var leaf = lawn.Mesh!.Primitives.Single();
        check("Graphics lawn casts no shadow while the near grass keeps its own",
            lawn.ShadowMesh is { Primitives.Count: 0 } && node.ShadowMesh is null);
        var animated = Deform(lawn, new Vector3(4, 0, -4));
        check("Graphics lawn keeps the authored cutout UVs and bends above the planted roots",
            leaf.TexCoords.Single().SequenceEqual(atlas.Concat(atlas)) && leaf.Indices!.SequenceEqual([0u, 1u, 2u, 3u, 4u, 5u]) &&
            new[] { 0, 3 }.All(i => Vector3.Distance(leaf.Positions[i], animated[i]) < .00001f) &&
            new[] { 2, 5 }.All(i => (animated[i] - leaf.Positions[i]) is { X: > 0, Z: < 0 }));
    }

    private static Vector3[] Deform(Node node, Vector3 velocity)
    {
        GraphicsGrassTile.SetWind(node, velocity);
        Span<Matrix4x4> joints = stackalloc Matrix4x4[2];
        node.Skin!.ComputeJointMatrices(node, joints);
        var leaf = node.Mesh!.Primitives.Single();
        var animated = new Vector3[leaf.VertexCount];
        Skin.Deform(leaf, joints, animated);
        return animated;
    }
}
