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
        var settings = WorldSceneryPlan.Settings(descriptor.Id);
        switch (descriptor.Id)
        {
            case "tree.pine":
                double[] tree = [.. settings];
                tree[5] = descriptor.GroundSink;
                foreach (var pine in WorldGeneratedModel.Create(descriptor))
                {
                    Scene.Add(new Node("scatter-tree.pine") { Mesh = pine.Mesh, Instances = Scatter("tree", "tree.pine", tree, "tree.pine", "pine:", "tree.pine",
                        pine.Shape, pine.Radius, pine.CameraShape) });
                    RainSplashes.Register(pine.Mesh, _garden.Scatters.All[^1]);
                }
                break;
            case "rock.boulder":
                foreach (var stone in WorldGeneratedModel.Create(descriptor))
                {
                    var name = stone.Mesh.Name!;
                    Scene.Add(new Node("scatter-" + name) { Mesh = stone.Mesh, Instances = Scatter("instances", name, settings, descriptor.Id, $"scenery:{name}:", descriptor.Id,
                        stone.Shape, stone.Radius) });
                    Scene.Add(new Node($"scatter-{name}-loose") { Mesh = stone.Mesh, Instances = ScatterLooseStones(stone, name + "-loose", descriptor.Id) });
                }
                break;
            default:
                if (descriptor.Category == "character")
                    AddCharacter(descriptor, descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal));
                AddCrowdBody(descriptor);
                break;
        }
    }
}
