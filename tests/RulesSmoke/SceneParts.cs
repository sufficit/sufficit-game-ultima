using System.Numerics;
using Sufficit.Graphics;

/// <summary>
/// What makes the renderer rebuild its part table when it changes: the nodes, their meshes, copies and material values.
/// An effect that plays every frame must leave all of it as it was built.
/// </summary>
internal static class SceneParts
{
    internal static (Node, object?, object?, object?, Vector4?)[] Of(Scene scene) => [.. scene.Nodes.SelectMany(node =>
        node.Mesh!.Primitives.Select(part =>
            (node, (object?)node.Mesh, (object?)node.Instances, (object?)part.Material, part.Material?.BaseColorFactor)))];
}
