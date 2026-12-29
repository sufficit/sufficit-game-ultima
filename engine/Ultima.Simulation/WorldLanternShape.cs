using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The measurements of a garden lantern, in metres at scale 1, and the shape that blocks the player and the camera.
/// Only the post's height varies. It uses no renderer type; a view draws the lantern with the same figures.
/// </summary>
internal static class WorldLanternShape
{
    internal const int Sides = 8, RoofSides = 4;
    internal const float BaseHeight = .14f, BaseRadius = .17f, BaseCenter = .07f;
    internal const float PostRadius = .05f;
    internal const float RoofHeight = .13f, RoofBottomRadius = .21f, RoofTopRadius = .05f;
    internal const float GlassWidth = .26f, GlassHeight = .32f;

    internal static float PostCenter(float pole) => BaseCenter + pole / 2;

    internal static float RoofCenter(float pole) => pole + .39f;

    internal static float GlassCenter(float pole) => pole + .17f;

    internal static ObstacleShape Create(float pole)
    {
        var triangles = new List<Vector3>();
        Cylinder(triangles, BaseCenter, BaseHeight, BaseRadius, BaseRadius, Sides);
        Cylinder(triangles, PostCenter(pole), pole, PostRadius, PostRadius, Sides);
        Cylinder(triangles, RoofCenter(pole), RoofHeight, RoofBottomRadius, RoofTopRadius, RoofSides);
        Box(triangles, GlassCenter(pole), GlassWidth, GlassHeight);
        return new(triangles, triangles);
    }

    // A capped cylinder or frustum along Y.
    private static void Cylinder(List<Vector3> triangles, float center, float height, float bottomRadius, float topRadius, int sides)
    {
        Vector3 bottom = new(0, center - height / 2, 0), top = new(0, center + height / 2, 0);
        for (var i = 0; i < sides; i++)
        {
            Vector3 a = bottom + Rim(i, bottomRadius), b = bottom + Rim(i + 1, bottomRadius);
            Vector3 c = top + Rim(i + 1, topRadius), d = top + Rim(i, topRadius);
            triangles.AddRange([a, b, c, a, c, d, bottom, a, b, top, c, d]);
        }

        Vector3 Rim(int side, float radius)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * side / sides);
            return new(cos * radius, 0, sin * radius);
        }
    }

    private static void Box(List<Vector3> triangles, float center, float width, float height)
    {
        var half = new Vector3(width, height, width) / 2;
        ReadOnlySpan<int> faces = [0, 1, 3, 2, 4, 5, 7, 6, 0, 1, 5, 4, 2, 3, 7, 6, 0, 2, 6, 4, 1, 3, 7, 5];
        for (var i = 0; i < faces.Length; i += 4)
        {
            Vector3 a = Corner(faces[i]), b = Corner(faces[i + 1]), c = Corner(faces[i + 2]), d = Corner(faces[i + 3]);
            triangles.AddRange([a, b, c, a, c, d]);
        }

        Vector3 Corner(int i) => new((i & 1) == 0 ? -half.X : half.X, center + ((i & 2) == 0 ? -half.Y : half.Y),
            (i & 4) == 0 ? -half.Z : half.Z);
    }
}
