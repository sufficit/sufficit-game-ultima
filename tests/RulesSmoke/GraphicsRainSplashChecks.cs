using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class GraphicsRainSplashChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static Mesh Plant(string material)
        {
            var mesh = new Mesh { Name = "plant" };
            mesh.Primitives.Add(new MeshPrimitive
            {
                Positions = [new(-1, 1, -1), new(1, 1, -1), new(1, 1, 1), new(-1, 1, 1), new(0, 0, 0)],
                Indices = [0, 2, 1, 0, 3, 2], Material = new Material { Name = material },
            });
            return mesh;
        }
        static GraphicsScatterSet Copies()
        {
            var set = new GraphicsScatterSet("fern:", "flora.fern", [new(5, 0, 0), new(40, 0, 0)],
                [Quaternion.Identity, Quaternion.Identity], [Vector3.One, Vector3.One]);
            set.Refresh((_, _, _, _) => false);
            return set;
        }

        var scene = new Scene();
        var splashes = new GraphicsRainSplashes(scene);
        var set = Copies();
        splashes.Register(Plant("Leaves"), set);
        var built = SceneParts.Of(scene);
        int Most(float rain, double from)
        {
            var most = 0;
            for (var i = 0; i < 60; i++)
            {
                splashes.Advance(from + i * .05, rain, Vector3.Zero);
                most = Math.Max(most, splashes.Visible);
            }
            return most;
        }
        check("Drops do not break on plants in clear weather", Most(0, 0) == 0);
        check("Rain breaks on the near plant only", Most(1, 10) is > 0 and <= WorldRainSplashes.PerPlant);
        for (var i = 0; i < 40 && splashes.Visible == 0; i++) splashes.Advance(20 + i * .05, 1, Vector3.Zero);
        var shown = scene.Nodes.Where(node => node.Visible).ToArray();
        check("A splash sits on the leaves the drop reaches", shown.Length > 0 && shown.All(node =>
            Math.Abs(node.Translation.X - 5) <= 1 && Math.Abs(node.Translation.Z) <= 1 && node.Translation.Y is > 1 and < 1.1f && node.Scale.X >= .035f));
        set.Refresh((x, _, _, _) => x < 10);
        check("A collected plant takes no drops", Most(1, 30) == 0);
        check("Splashes never edit a node list, mesh or material", built.Length > 0 && built.SequenceEqual(SceneParts.Of(scene)));

        var bare = new GraphicsRainSplashes(new Scene());
        bare.Register(Plant("bark"), Copies());
        bare.Advance(0, 1, Vector3.Zero);
        check("A plant without foliage takes no drops", bare.Visible == 0);
    }
}
