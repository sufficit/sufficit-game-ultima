using System.Numerics;
using System.Runtime.InteropServices.JavaScript;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Effects;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // The result contains one nonnegative flex distance (local metres) per vertex,
    // followed by XYZ rain contacts. The renderer supplies each instance's direction.
    [JSExport]
    internal static double[] BuildFoliage(double[] positions, int[] triangles, bool continuousCrown)
    {
        var vertices = new Vector3[positions.Length / 3];
        for (var i = 0; i < vertices.Length; i++)
            vertices[i] = new((float)positions[i * 3], (float)positions[i * 3 + 1], (float)positions[i * 3 + 2]);

        var primitive = new MeshPrimitive
        {
            Positions = vertices,
            Indices = Array.ConvertAll(triangles, index => (uint)index),
            Material = new Material { DoubleSided = true }
        };
        var mesh = new Mesh();
        mesh.Primitives.Add(primitive);
        var scene = new Scene();
        scene.Add(new Node { Mesh = mesh });
        var contacts = FoliageResponse.SampleRainContacts(scene, scene.ComputeBounds(), new HashSet<MeshPrimitive> { primitive });
        var result = new double[vertices.Length + contacts.Length * 3];
        if (continuousCrown)
        {
            // The model has solid tiers. Keep the central stem fixed and deform
            // the exposed skirt tips, where the silhouette reads as branches.
            var radius = vertices.Max(vertex => MathF.Sqrt(vertex.X * vertex.X + vertex.Z * vertex.Z));
            radius = Math.Max(.001f, radius);
            foreach (var index in triangles)
            {
                var vertex = vertices[index];
                var fraction = MathF.Sqrt(vertex.X * vertex.X + vertex.Z * vertex.Z) / radius;
                result[index] = .36f * radius * fraction * fraction;
            }
        }
        else
        {
            // Retain the leaf-card hinge weights from Sufficit Graphics. Removing
            // the signed axes and phase leaves only how freely each vertex can flex.
            var (a, b) = FoliageResponse.BuildShapes(primitive);
            foreach (var index in triangles)
                result[index] = 1.35f * MathF.Sqrt(a[index].LengthSquared() + b[index].LengthSquared());
        }
        var offset = vertices.Length;
        foreach (var contact in contacts)
        {
            result[offset++] = contact.X;
            result[offset++] = contact.Y;
            result[offset++] = contact.Z;
        }
        return result;
    }

    [JSExport]
    internal static double FoliageWetness(double wetness, double rain, double elapsed) =>
        FoliageResponse.AdvanceWetness((float)wetness, (float)rain, (float)elapsed, .29f, .16f, .92f);
}
