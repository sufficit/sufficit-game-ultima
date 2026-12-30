using Sufficit.Graphics;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// A model generated in C# with its copies already planted in the garden, ready for a view to draw.
/// <paramref name="Key"/> names the scatter in the parity probe; <paramref name="Name"/> names what is drawn.
/// </summary>
internal sealed record WorldGeneratedScatter(string Name, string Key, string IdPrefix, string Asset, Mesh Mesh,
    WorldScatterCopies Copies, ObstacleShape? Shape, double Radius, ObstacleShape? CameraShape = null)
{
    internal const string Pine = "tree.pine", Boulder = "rock.boulder";

    /// <summary>
    /// Plants the pines or the boulders, each boulder followed by its loose stones. Other models are not scattered.
    /// </summary>
    internal static List<WorldGeneratedScatter> Plant(ModelDescriptor descriptor, TerrainSurface surface)
    {
        List<WorldGeneratedScatter> planted = [];
        if (descriptor.Id is not (Pine or Boulder)) return planted;
        var (guideX, guideZ) = (WorldCast.Current.GuideX, WorldCast.Current.GuideZ);
        double[] settings = [.. WorldSceneryPlan.Settings(descriptor.Id)];
        // The model, not the catalog, says how deep a pine's trunk goes into the ground.
        if (descriptor.Id == Pine) settings[5] = descriptor.GroundSink;
        foreach (var model in WorldGeneratedModel.Create(descriptor))
        {
            if (descriptor.Id == Pine)
            {
                planted.Add(new(Pine, Pine, "pine:", Pine, model.Mesh,
                    WorldScatterCopies.Plant("tree", Pine, settings, surface, guideX, guideZ),
                    model.Shape, model.Radius, model.CameraShape));
                continue;
            }
            var name = model.Mesh.Name!;
            var loose = name + "-loose";
            planted.Add(new(name, Boulder, $"scenery:{name}:", Boulder, model.Mesh,
                WorldScatterCopies.Plant("instances", name, settings, surface, guideX, guideZ), model.Shape, model.Radius));
            planted.Add(new(loose, loose, $"scenery:{loose}:", Boulder, model.Mesh,
                model.PlantLoose(loose, surface, guideX, guideZ), model.Solid, 0));
        }
        return planted;
    }
}
