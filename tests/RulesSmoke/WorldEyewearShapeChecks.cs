using System.Numerics;
using Ultima.Terrain;

// Glasses take shape with no scene, page or graphics card.
internal static class WorldEyewearShapeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var frame = WorldEyewearShape.Frame();
        var left = WorldEyewearShape.Lens(-1);
        var right = WorldEyewearShape.Lens(1);
        check("the frame joins two rims, two temples and a bridge",
            frame.Points.Length == 616 && frame.Triangles.Length == 3552);
        check("each lens is a centre and two rings",
            left.Points.Length == 57 && left.Triangles.Length == 252 && right.Points.Length == 57);
        check("every triangle of the glasses uses points that exist", Whole(frame) && Whole(left) && Whole(right));
        check("each lens sits on its own side of the nose",
            left.Points.All(p => p.X < 0) && right.Points.All(p => p.X > 0));
        check("a lens is as wide and tall as its rim",
            Near(right.Points.Max(p => p.X), .063f) && Near(right.Points.Min(p => p.X), .007f) &&
            Near(right.Points.Max(p => p.Y), 1.5915f) && Near(right.Points.Min(p => p.Y), 1.5565f));
        check("a lens bulges forward at its centre", Near(right.Points[0].Z, .17192f));
        check("the temples reach back to the ears", frame.Points.Min(p => p.Z) is > .011f and < .015f);
        check("the frame is as wide on both sides",
            Near(frame.Points.Max(p => p.X), -frame.Points.Min(p => p.X)));
        check("the frame is dark acetate and the lenses are clear, smooth glass",
            WorldEyewearShape.FrameColour == new Vector3(.067f, .054f, .048f) && WorldEyewearShape.FrameRoughness == .26f &&
            WorldEyewearShape.LensColour == new Vector4(.7f, .86f, .94f, .16f) && WorldEyewearShape.LensRoughness == .09f);
    }

    private static bool Whole((Vector3[] Points, uint[] Triangles) shape) =>
        shape.Triangles.Length % 3 == 0 && shape.Triangles.All(i => i < shape.Points.Length);

    private static bool Near(float value, float expected) => Math.Abs(value - expected) < 1e-5f;
}
