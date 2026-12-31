using System.Numerics;
using Sufficit.Graphics;
using Ultima.Terrain.Graphics;

internal static class GraphicsFallingFlowerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var scene = new Scene();
        var flowers = new GraphicsFallingFlowers(scene, "test-flowers", Vector3.One, new(4));
        var copies = scene.Nodes.Single(node => node.Name == "test-flowers").Instances!;
        check("Flowers that never fell are not drawn", !copies.IsVisible(0));
        var built = SceneParts.Of(scene);
        flowers.World.Shed(new(3, 0, 50), 11);
        flowers.Draw();
        var (world, drawn) = (flowers.World.Position(0), copies.Translation(0));
        check("A flower is drawn where the engine put it, with Z mirrored", copies.IsVisible(0) && !copies.IsVisible(1)
            && Vector3.Distance(drawn, new(world.X, world.Y + .02f, -world.Z)) < 1e-4f);

        // Falling, resting and shrinking away: about two minutes.
        var rested = false;
        for (var i = 0; i < 1200; i++)
        {
            flowers.World.Advance(.1f, i * .1, 1, (_, _) => 0);
            flowers.Draw();
            rested |= flowers.World.Resting == 1;
        }
        check("A flower that fell and rested is no longer drawn", rested && !copies.IsVisible(0));
        check("Falling flowers never edit a node list, mesh or material", built.Length > 0 && built.SequenceEqual(SceneParts.Of(scene)));
    }
}
