using System.Numerics;
using System.Runtime.InteropServices.JavaScript;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Effects;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // Inputs and results use the renderer prototype's local axes and metres. The result contains
    // two full XYZ displacement buffers followed by XYZ rain contacts. No work is repeated per instance.
    [JSExport]
    internal static double[] BuildFoliage(double[] positions, int[] triangles)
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
        var (a, b) = FoliageResponse.BuildShapes(primitive);
        var mesh = new Mesh();
        mesh.Primitives.Add(primitive);
        var scene = new Scene();
        scene.Add(new Node { Mesh = mesh });
        var contacts = FoliageResponse.SampleRainContacts(scene, scene.ComputeBounds(), new HashSet<MeshPrimitive> { primitive });
        var result = new double[(a.Length + b.Length + contacts.Length) * 3];
        var offset = 0;
        foreach (var buffer in new[] { a, b, contacts })
        foreach (var vector in buffer)
        {
            result[offset++] = vector.X;
            result[offset++] = vector.Y;
            result[offset++] = vector.Z;
        }
        return result;
    }

    [JSExport]
    internal static double FoliageWetness(double wetness, double rain, double elapsed) =>
        FoliageResponse.AdvanceWetness((float)wetness, (float)rain, (float)elapsed, .29f, .16f, .92f);
}
