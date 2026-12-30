using System.Numerics;
using Ultima.Terrain;

// The shape of painted water, with no scene, page or graphics card.
internal static class WorldWaterShapeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const float radius = 3;
        var rim = Enumerable.Range(0, WorldWaterShape.Sides).Select(i => WorldWaterShape.RimPoint(i, radius)).ToArray();
        check("Painted water is a flat disc of 24 sides as wide as its brush",
            rim.Length == 24 && rim.All(point => point.Place.Y == 0 && Math.Abs(point.Place.Length() - radius) < 1e-5f));
        check("The ripples of painted water follow east and north",
            Vector2.Distance(rim[0].Ripple, new(1, .5f)) < 1e-6f && Vector2.Distance(rim[6].Ripple, new(.5f, 0)) < 1e-6f &&
            Vector3.Distance(rim[0].Place, new(radius, 0, 0)) < 1e-5f && Vector3.Distance(rim[6].Place, new(0, 0, radius)) < 1e-5f);
        check("The ripple image is centred on painted water and stays inside its edges",
            WorldWaterShape.RippleSize == 128 && WorldWaterShape.CentreRipple == new Vector2(.5f, .5f) &&
            rim.All(point => Math.Abs(Vector2.Distance(point.Ripple, WorldWaterShape.CentreRipple) - .5f) < 1e-6f));
    }
}
