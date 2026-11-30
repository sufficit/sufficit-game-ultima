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
            // The procedural crown is a solid mesh. Fix its lower edge and scale
            // deflection quadratically with height to keep the trunk join intact.
            var bottom = primitive.Bounds.Min.Y;
            var height = Math.Max(.001f, primitive.Bounds.Max.Y - bottom);
            foreach (var index in triangles)
            {
                var fraction = (vertices[index].Y - bottom) / height;
                result[index] = .09f * height * fraction * fraction;
            }
        }
        else
        {
            // Retain the leaf-card hinge weights from Sufficit Graphics. Removing
            // the signed axes and phase leaves only how freely each vertex can flex.
            var (a, b) = FoliageResponse.BuildShapes(primitive);
            foreach (var index in triangles)
                result[index] = .85f * MathF.Sqrt(a[index].LengthSquared() + b[index].LengthSquared());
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
