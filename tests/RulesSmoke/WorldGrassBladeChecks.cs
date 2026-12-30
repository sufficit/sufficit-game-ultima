using Ultima.Terrain;

// How grass gives way is decided with no scene, page or graphics card.
internal static class WorldGrassBladeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("The root of a blade never sways", WorldGrassBlade.Sway(0) == 0 && WorldGrassBlade.Sway(-.05f) == 0);
        check("Halfway up, a blade follows a quarter of the wind", Math.Abs(WorldGrassBlade.Sway(.05f) - .25f) < 1e-6f);
        check("From 10 cm up a blade follows all of the wind", Math.Abs(WorldGrassBlade.Sway(.1f) - 1) < 1e-6f && WorldGrassBlade.Sway(.4f) == 1);
        check("Grass follows most of a shoe's press", WorldGrassBlade.PressResponse == .88f);
        check("Grass is tinted green and glows a little in the shade",
            WorldGrassBlade.Tint is { X: .86f, Y: .93f, Z: .82f } && WorldGrassBlade.Glow is { X: .06f, Y: .10f, Z: .03f });
        check("Far grass shines less than near grass", WorldGrassBlade.NearRoughness == .85f && WorldGrassBlade.FarRoughness == 1);
    }
}
