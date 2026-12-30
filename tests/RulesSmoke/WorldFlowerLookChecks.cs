using System.Numerics;
using Ultima.Terrain;

// The look of a fallen flower is decided with no scene, page or graphics card.
internal static class WorldFlowerLookChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var rim = Enumerable.Range(0, WorldFlowerLook.Rim).Select(WorldFlowerLook.RimPoint).ToArray();
        static float Reach(Vector3 place) => new Vector2(place.X, place.Z).Length();
        check("A fallen flower has five petals", rim.Count(point => point.Tint == Vector4.One) == 5);
        check("Every petal of a flower reaches its radius", rim.Where((_, i) => i % 2 == 0).All(point => Math.Abs(Reach(point.Place) - .085f) < 1e-5f));
        check("The notches between petals are shorter, lower and darker", rim.Where((_, i) => i % 2 == 1).All(point =>
            Reach(point.Place) < .05f && point.Place.Y < rim[0].Place.Y && point.Tint == new Vector4(.88f, .85f, .85f, 1)));
        check("The centre of a flower keeps its deeper tint", WorldFlowerLook.CentreTint == new Vector4(.72f, .5f, .45f, 1));
        check("Flowers keep their distances", WorldFlowerLook.DrawDistance == 60 && WorldFlowerLook.FadeDistance == 10 && WorldFlowerLook.ShadowDistance == 12);
    }
}
