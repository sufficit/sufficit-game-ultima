using System.Numerics;
using Sufficit.Graphics.Formats.Gltf;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// The pine file the game serves becomes a prototype and a collision shape with no scene, page or graphics card.
internal static class ModelPrototypeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const string asset = "flora.pine";
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var bytes = File.ReadAllBytes(Path.Combine(root, "assets", "glb", asset + ".glb"));
        const double size = 6;

        var source = GltfReader.Read(bytes);
        GraphicsFoliageWind.Apply(asset, source);
        var mesh = ModelPrototype.Bake(source, size, asset);
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions) (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
        var extent = max - min;
        var largest = Math.Max(extent.X, Math.Max(extent.Y, extent.Z));
        check("A model file becomes a prototype no larger than its size, above its origin",
            largest > size / 2 && largest < size + 1e-3 && min.Y > -1e-3);

        var limbs = Circles(mesh);
        check("The shape read from a model file blocks with its trunk and its branches", limbs > 1);
        check("The leaves of a model file add nothing to its collision",
            Circles(ModelPrototype.Bake(GltfReader.Read(bytes), size, asset)) > limbs);
    }

    private static int Circles(Sufficit.Graphics.Mesh mesh)
    {
        List<double> colliders = [];
        GraphicsObstacleShape.From(mesh).Append(colliders, [], Vector3.Zero, Quaternion.Identity, Vector3.One, 0, .1, 0);
        return colliders.Count / PlayerMovement.ColliderStride;
    }
}
