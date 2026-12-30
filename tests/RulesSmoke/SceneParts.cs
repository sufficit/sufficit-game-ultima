using System.Numerics;
using Sufficit.Graphics;

/// <summary>
/// The nodes, their meshes, copies, materials and base colours. An effect that plays every frame must leave all of it as
/// it was built. Colour is stricter than the renderer, which rebuilds for it only with alpha cut-outs or transmission.
/// </summary>
internal static class SceneParts
{
    internal static (Node, object?, object?, object?, Vector4?)[] Of(Scene scene) => [.. scene.Nodes.SelectMany(node =>
        node.Mesh!.Primitives.Select(part =>
            (node, (object?)node.Mesh, (object?)node.Instances, (object?)part.Material, part.Material?.BaseColorFactor)))];
}
