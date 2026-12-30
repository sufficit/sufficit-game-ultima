using System.Numerics;
using Ultima.Terrain;

// The look of painted water is decided with no scene, page or graphics card.
internal static class WorldWaterLookChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var look = WorldWaterLook.Painted;
        check("Painted water keeps its blue", look.Colour == new Vector3(.10f, .34f, .55f));
        check("Painted water glows faintly, less than its own colour",
            look.Glow == new Vector3(.02f, .05f, .08f) && Vector3.Min(look.Glow, look.Colour) == look.Glow);
        check("The ground shows through painted water", look.Opacity == .74f);
        check("Painted water is smooth enough to shine", look.Roughness == .12f);
    }
}
