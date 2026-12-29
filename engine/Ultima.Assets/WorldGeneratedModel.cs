using System.Numerics;
using Sufficit.Graphics;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// One scattered mesh of a model generated in C# (tree.pine, rock.boulder) with what it blocks, built from its
/// descriptor without a view.
/// </summary>
internal sealed class WorldGeneratedModel
{
    private WorldGeneratedModel(Mesh mesh, ModelDescriptor descriptor, ObstacleShape? camera = null)
    {
        Mesh = mesh;
        Solid = GraphicsObstacleShape.From(mesh);
        Radius = descriptor.CollisionRadius;
        Shape = Radius > 0 ? Solid : null;
        CameraShape = camera;
    }

    internal Mesh Mesh { get; }

    /// <summary>The whole geometry, which the loose stones block with at any collision radius.</summary>
    internal ObstacleShape Solid { get; }

    /// <summary>What blocks the player, or null when the descriptor has no collision radius.</summary>
    internal ObstacleShape? Shape { get; }

    /// <summary>What stops the camera when it differs from <see cref="Shape"/>.</summary>
    internal ObstacleShape? CameraShape { get; }

    /// <summary>Collision radius per unit of scale.</summary>
    internal double Radius { get; }

    /// <summary>
    /// Plants the small stones a player can lift: copies of this mesh at hand size, resting on their lowest point.
    /// </summary>
    internal WorldScatterCopies PlantLoose(string seedId, TerrainSurface surface, double guideX, double guideZ)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var primitive in Mesh.Primitives)
            foreach (var point in primitive.Positions) (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
        var size = max - min;
        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.LooseStones(plan, seedId, Math.Max(size.X, Math.Max(size.Y, size.Z)));
        return WorldScatterCopies.Plant(plan, surface, guideX, guideZ, min.Y);
    }

    /// <summary>The meshes a descriptor scatters: one for a pine, one per group for other models.</summary>
    internal static WorldGeneratedModel[] Create(ModelDescriptor descriptor)
    {
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal);
        MeshPrimitive Part(PartGroup group) => GraphicsModelBuilder.Group(group, materials.GetValueOrDefault(group.Material));

        if (descriptor.Id != "tree.pine")
            return [.. descriptor.Groups.Select(group => new WorldGeneratedModel(
                One($"model-{descriptor.Id}-{group.Id}", Part(group)), descriptor))];

        // Trunk and crown share every tree's transform, so one mesh carries both groups.
        var pine = new Mesh { Name = "model-tree.pine" };
        foreach (var group in descriptor.Groups) pine.Primitives.Add(Part(group));
        // The camera passes through the crown and stops at the trunk, the first group.
        return [new(pine, descriptor, GraphicsObstacleShape.From(One("trunk", pine.Primitives[0])))];
    }

    private static Mesh One(string name, MeshPrimitive primitive)
    {
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        return mesh;
    }
}
