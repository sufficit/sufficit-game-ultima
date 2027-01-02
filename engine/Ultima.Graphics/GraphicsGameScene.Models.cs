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
        switch (descriptor.Id)
        {
            case WorldGeneratedScatter.Pine or WorldGeneratedScatter.Boulder:
                foreach (var model in WorldGeneratedScatter.Plant(descriptor, _world.Ground.Surface))
                {
                    Scene.Add(new Node("scatter-" + model.Name) { Mesh = model.Mesh, Instances = Scatter(model.Mesh, model.Copies, model.Key, model.IdPrefix,
                        model.Asset, model.Shape, model.Radius, model.CameraShape) });
                    if (model.Asset == WorldGeneratedScatter.Pine) RainSplashes.Register(model.Mesh, _garden.Scatters.All[^1]);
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
