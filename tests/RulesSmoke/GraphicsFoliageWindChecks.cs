using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Terrain.Graphics;

internal static class GraphicsFoliageWindChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static float[] Responses(string asset, params string[] names)
        {
            var mesh = new Mesh();
            foreach (var name in names) mesh.Primitives.Add(new MeshPrimitive { Positions = [], Material = new Material { Name = name } });
            var scene = new Scene();
            scene.Add(new Node("root")).AddChild(new Node("plant") { Mesh = mesh });
            GraphicsFoliageWind.Apply(asset, scene);
            return [.. mesh.Primitives.Select(primitive => primitive.Material!.WindResponse)];
        }
        check("The leaves of catalog plants follow the wind",
            Responses("scenery.bush", "bilberry_lod1")[0] > 0 && Responses("flora.fern", "Leaves")[0] > 0
            && Responses("flora.flowers", "Flowers")[0] > 0);
        check("The bark of a catalog pine has no wind response of its own",
            Responses("flora.pine", "Leaves_Pine", "Bark") is [> 0, 0]);
        check("Catalog objects that are not plants stay rigid", Responses("prop.log", "Leaves", "Flowers") is [0, 0]);
    }
}
