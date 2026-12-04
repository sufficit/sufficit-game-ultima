using System.Numerics;
using Sufficit.Graphics.Assets;
using Ultima.Terrain.Graphics;

internal static class GraphicsGrassRootChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // The clump heights deliberately differ from the drawn slope.
        double[] samples = [1, -.5, 2, .12, .3, 1, 2, .7, 3, .10, 2, 1];
        static double Slope(double x, double z) => .34 * x - .21 * z;
        var mesh = GraphicsGrassTile.Build("slope", samples, new Material(), Slope);
        var blade = mesh.Primitives.Single();
        GraphicsGrassTile.SetWind(mesh, new Vector3(-3, 0, 5));
        int[] roots = [0, 1, 7, 8, 12, 13, 17, 18, 24, 25, 29, 30];
        int[] tips = [6, 11, 16, 23, 28, 33];

        Vector3 WindDelta(int i) => blade.Targets[0].Positions![i] * mesh.MorphWeights[0] +
            blade.Targets[1].Positions![i] * mesh.MorphWeights[1];

        check("Graphics grass seats each root pair below its own rendered ground on a slope",
            roots.Chunk(2).All(pair =>
            {
                var center = (blade.Positions[pair[0]] + blade.Positions[pair[1]]) * .5f;
                return Math.Abs(center.Y - (Slope(center.X, -center.Z) - .012)) < .00001;
            }));
        check("Graphics wind leaves every grass root in place and bends the tips in the breeze",
            roots.All(i => WindDelta(i) == Vector3.Zero) &&
            tips.All(i => WindDelta(i) is { X: < 0, Y: 0, Z: > 0 }));
        GraphicsGrassTile.SetWind(mesh, Vector3.Zero);
        check("Graphics grass returns to its static shape in still air", tips.All(i => WindDelta(i) == Vector3.Zero));
    }
}
