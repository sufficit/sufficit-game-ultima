using System.Globalization;
using System.Numerics;
using System.Text;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// World bounds of each placement in engine coordinates, from its local box as Babylon.js measures instances, (left-handed, Z mirrored back) as JSON
    /// {uid: [min x, min y, min z, max x, max y, max z]}, so tests can compare them with the Babylon.js meshes.
    /// </summary>
    internal string PlacementBoundsJson()
    {
        var json = new StringBuilder("{");
        foreach (var (uid, node) in Placements.Drawn)
        {
            // As Babylon.js measures an instance: the prototype's local box, its eight corners moved to the world.
            Matrix4x4.Invert(node.WorldMatrix, out var toLocal);
            Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
            foreach (var part in node.Traverse())
            {
                if (part.Mesh is null) continue;
                var local = part.WorldMatrix * toLocal;
                foreach (var primitive in part.Mesh.Primitives)
                    foreach (var position in primitive.Positions ?? [])
                    {
                        var p = Vector3.Transform(position, local);
                        low = Vector3.Min(low, p);
                        high = Vector3.Max(high, p);
                    }
            }
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            for (var corner = 0; corner < 8; corner++)
            {
                var p = Vector3.Transform(new Vector3((corner & 1) == 0 ? low.X : high.X, (corner & 2) == 0 ? low.Y : high.Y,
                    (corner & 4) == 0 ? low.Z : high.Z), node.WorldMatrix);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            if (json.Length > 1) json.Append(',');
            json.Append('"').Append(uid).Append("\":[");
            float[] values = [min.X, min.Y, -max.Z, max.X, max.Y, -min.Z];
            json.Append(string.Join(',', values.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture)))).Append(']');
        }
        return json.Append('}').ToString();
    }
}
