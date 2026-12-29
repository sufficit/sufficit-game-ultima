using System.Numerics;
using Sufficit.Graphics;
using Ultima.Models.Core;
using Ultima.Models.Rocks;
using Ultima.Models.Trees;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class WorldGeneratedModelChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var tree = new PineTree().Build(ModelParams.Default);
        var pines = WorldGeneratedModel.Create(tree);
        check("A generated pine is one mesh with its trunk and crown", pines.Length == 1 &&
            pines[0].Mesh.Name == "model-tree.pine" && pines[0].Mesh.Primitives.Count == tree.Groups.Count);
        var pine = pines[0];
        check("A generated pine blocks as the 3D scene made it block", pine.Radius == tree.CollisionRadius &&
            pine.Shape is { } solid && Same(solid, Drawn(tree, tree.Groups), pine.Radius));

        // At 2.2 m the crown is around the trunk: the player's shape is met first, the camera goes on to the trunk.
        var from = new Vector3(5, 2.2f, .03f);
        var crown = pine.Shape!.Hit(from, -Vector3.UnitX, 10, Vector3.Zero, Quaternion.Identity, Vector3.One);
        var trunk = pine.CameraShape?.Hit(from, -Vector3.UnitX, 10, Vector3.Zero, Quaternion.Identity, Vector3.One) ?? 0;
        check("The camera passes a generated pine's crown and stops at its trunk", crown < 4.5f && trunk is > 4.7f and < 5);

        var rock = new Boulder().Build(ModelParams.Default);
        var stones = WorldGeneratedModel.Create(rock);
        check("A generated boulder has one mesh per group, named as the scatter seeds expect",
            stones.Select(stone => stone.Mesh.Name).SequenceEqual(rock.Groups.Select(group => $"model-rock.boulder-{group.Id}")));
        check("A generated boulder blocks as the 3D scene made it block, whole and as a loose stone",
            stones.Zip(rock.Groups).All(pair => pair.First.CameraShape is null && pair.First.Shape is { } shape &&
                Same(shape, Drawn(rock, [pair.Second]), pair.First.Radius) &&
                Same(pair.First.Solid, Drawn(rock, [pair.Second]), 0)));

        var limits = WorldSceneryPlan.Limits.LooseStones;
        var ground = new TerrainSurface(flatHeight: 0);
        var loose = stones[0].PlantLoose("model-rock.boulder-loose", ground, 0, 0);
        var points = stones[0].Mesh.Primitives.SelectMany(primitive => primitive.Positions).ToArray();
        var lowest = points.Min(point => point.Y);
        var span = Math.Max(points.Max(point => point.X) - points.Min(point => point.X),
            Math.Max(points.Max(point => point.Y) - lowest, points.Max(point => point.Z) - points.Min(point => point.Z)));
        check("Loose stones are planted at hand size", loose.Count > 0 &&
            loose.Scales.All(scale => scale.X * span >= limits.MinScale - 1e-3 && scale.X * span <= limits.MaxScale + 1e-3));
        var plan = new double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.LooseStones(plan, "model-rock.boulder-loose", span);
        var expected = WorldScatterCopies.Plant(plan, ground, 0, 0, lowest);
        check("Loose stones rest on their lowest point where the plan puts them", loose.Count == expected.Count &&
            loose.Translations.Zip(expected.Translations).All(pair => Vector3.Distance(pair.First, pair.Second) < 1e-4f));

        rock.CollisionRadius = 0;
        check("A generated model without a collision radius does not block",
            WorldGeneratedModel.Create(rock).All(stone => stone.Shape is null));
    }

    // The shape as the 3D scene read it from its own mesh before the engine built it.
    private static ObstacleShape Drawn(ModelDescriptor descriptor, IEnumerable<PartGroup> groups)
    {
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material);
        var mesh = new Mesh();
        foreach (var group in groups) mesh.Primitives.Add(GraphicsModelBuilder.Group(group, materials.GetValueOrDefault(group.Material)));
        return GraphicsObstacleShape.From(mesh);
    }

    private static bool Same(ObstacleShape shape, ObstacleShape expected, double radius)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .4f);
        List<double> colliders = [], steps = [], expectedColliders = [], expectedSteps = [];
        var blocks = shape.Append(colliders, steps, new(3, 1, -5), turn, new(1.2f, .9f, 1.2f), radius, 0, 2);
        expected.Append(expectedColliders, expectedSteps, new(3, 1, -5), turn, new(1.2f, .9f, 1.2f), radius, 0, 2);
        return blocks && colliders.SequenceEqual(expectedColliders) && steps.SequenceEqual(expectedSteps);
    }
}
