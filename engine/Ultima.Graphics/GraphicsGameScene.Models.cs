using System.Text.Json;
using Sufficit.Graphics;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Procedural models from the C# descriptors (the runtime model packages). Pines and boulders are scattered as in
    // the Babylon.js game; grass tufts are collection targets it keeps invisible, and characters stand in their rest pose (AddCharacter).
    private readonly HashSet<string> _models = new(StringComparer.Ordinal);

    /// <summary>Registers one model descriptor (JSON from ModelJsonContext) and scatters it when the garden uses it.</summary>
    internal void AddModel(string json)
    {
        if (JsonSerializer.Deserialize(json, ModelJsonContext.Default.ModelDescriptor) is not { } descriptor || !_models.Add(descriptor.Id)) return;
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal);
        var settings = WorldSceneryPlan.Settings(descriptor.Id);
        switch (descriptor.Id)
        {
            case "tree.pine":
                // Trunk and crown share every tree's transform, so one mesh carries both groups.
                var pine = new Mesh { Name = "model-tree.pine" };
                foreach (var group in descriptor.Groups)
                    pine.Primitives.Add(GraphicsModelBuilder.Group(group, materials.GetValueOrDefault(group.Material)));
                // The camera passes through the crown and stops at the trunk, the first group.
                var trunk = new Mesh();
                trunk.Primitives.Add(pine.Primitives[0]);
                double[] tree = [.. settings];
                tree[5] = descriptor.GroundSink;
                Scene.Add(new Node("scatter-tree.pine") { Mesh = pine, Instances = Scatter("tree", "tree.pine", tree, "tree.pine", "pine:", "tree.pine",
                    Blocker(pine, descriptor), descriptor.CollisionRadius, GraphicsObstacleShape.From(trunk)) });
                RainSplashes.Register(pine, _scatters[^1]);
                break;
            case "rock.boulder":
                foreach (var group in descriptor.Groups)
                {
                    var name = $"model-{descriptor.Id}-{group.Id}";
                    var mesh = new Mesh { Name = name };
                    mesh.Primitives.Add(GraphicsModelBuilder.Group(group, materials.GetValueOrDefault(group.Material)));
                    Scene.Add(new Node("scatter-" + name) { Mesh = mesh, Instances = Scatter("instances", name, settings, descriptor.Id, $"scenery:{name}:", descriptor.Id,
                        Blocker(mesh, descriptor), descriptor.CollisionRadius) });
                    Scene.Add(new Node($"scatter-{name}-loose") { Mesh = mesh, Instances = ScatterLooseStones(mesh, name + "-loose", descriptor.Id) });
                }
                break;
            default:
                if (descriptor.Category == "character") AddCharacter(descriptor, materials);
                AddCrowdBody(descriptor);
                break;
        }
    }

    private static ObstacleShape? Blocker(Mesh mesh, ModelDescriptor descriptor) =>
        descriptor.CollisionRadius > 0 ? GraphicsObstacleShape.From(mesh) : null;
}
