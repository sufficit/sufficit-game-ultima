using System.Numerics;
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
        check("The planted lawn has its own green and glows a little in the shade",
            WorldGrassBlade.LawnTint is { X: .82f, Y: .92f, Z: .72f } && WorldGrassBlade.LawnGlow is { X: .05f, Y: .08f, Z: .025f });
        check("The planted lawn is a little smoother than wild grass", WorldGrassBlade.LawnRoughness == .82f);
        check("The tip of a blade leans 7.2 mm for each metre per second of wind",
            Vector3.Distance(WorldGrassBlade.Lean(new(10, 0, -5)), new(.072f, 0, -.036f)) < 1e-6f);
        check("Wind never lifts or sinks a blade, and still air leaves it upright",
            WorldGrassBlade.Lean(new(3, 8, 2)).Y == 0 && WorldGrassBlade.Lean(Vector3.Zero) == Vector3.Zero);
    }
}
