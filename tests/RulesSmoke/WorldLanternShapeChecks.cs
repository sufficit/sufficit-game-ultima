using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class WorldLanternShapeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        foreach (var pole in new[] { .5f, 1.4f, 5f })
        {
            // The lantern with the literal measurements the 3D scene drew before the engine held them.
            var metal = new Material();
            var drawn = new Node("lantern");
            Add(drawn, GraphicsShapes.Cylinder(.14f, .17f, .17f, 8, metal), .07f);
            Add(drawn, GraphicsShapes.Cylinder(pole, .05f, .05f, 8, metal), .07f + pole / 2);
            Add(drawn, GraphicsShapes.Cylinder(.13f, .21f, .05f, 4, metal), pole + .39f);
            Add(drawn, MeshBuilder.Box(new Vector3(.26f, .32f, .26f), metal), pole + .17f);
            var expected = GraphicsObstacleShape.From(drawn);
            var shape = WorldLanternShape.Create(pole);

            var place = new Vector3(3, 1, -5);
            var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .4f);
            var scale = new Vector3(1.2f, .9f, 1.1f);
            List<double> colliders = [], expectedColliders = [];
            var blocks = shape.Append(colliders, [], place, turn, scale, 0, 0, 2);
            expected.Append(expectedColliders, [], place, turn, scale, 0, 0, 2);
            check($"The engine's lantern with a {pole} m post blocks the player like the drawn one", blocks &&
                colliders.Count == expectedColliders.Count &&
                colliders.Zip(expectedColliders).All(pair => Math.Abs(pair.First - pair.Second) < 1e-4));

            // Level rays at every height, from around the lantern, some of them past its axis; plus rays from above.
            var same = true;
            var hits = 0;
            for (var i = 0; i < 400; i++)
            {
                var (sin, cos) = MathF.SinCos(i * 2.399f);
                var along = new Vector3(cos, 0, sin);
                var aside = new Vector3(-sin, 0, cos) * (.27f * ((i % 7 - 3) / 3f));
                var from = place + new Vector3(0, (pole + .5f) * (i + .5f) / 400, 0) - along * 2 + aside;
                Compare(from, along);
                Compare(place + new Vector3(cos, 0, sin) * (.25f * (i % 11 + .5f) / 11f) + Vector3.UnitY * 8, -Vector3.UnitY);
            }
            check($"The camera meets the engine's lantern with a {pole} m post where it is drawn", same && hits > 200);

            void Compare(Vector3 from, Vector3 along)
            {
                var hit = shape.Hit(from, along, 10, place, turn, scale);
                same &= Math.Abs(hit - expected.Hit(from, along, 10, place, turn, scale)) < 1e-3;
                if (hit < 10) hits++;
            }
        }
    }

    private static void Add(Node root, MeshPrimitive primitive, float height)
    {
        var mesh = new Mesh();
        mesh.Primitives.Add(primitive);
        root.AddChild(new Node("part") { Mesh = mesh, Translation = new(0, height, 0) });
    }
}
