using System.Numerics;
using Ultima.Terrain;

// The look of a dust puff is decided with no scene, page or graphics card.
internal static class WorldDustPuffChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A dust puff has the colour of dry dirt", WorldDustPuff.Colour is { X: .68f, Y: .565f, Z: .42f });
        check("The air holds 36 dust puffs, each fading in 5 steps", WorldDustPuff.Capacity == 36 && WorldDustPuff.Levels == 5);
        var pixels = WorldDustPuff.Paint();
        int Alpha(int x, int y) => pixels[(y * WorldDustPuff.Side + x) * 4 + 3];
        check("A dust puff is a white picture", pixels.Length == 32 * 32 * 4 &&
            Enumerable.Range(0, 32 * 32).All(i => pixels[i * 4] == 255 && pixels[i * 4 + 1] == 255 && pixels[i * 4 + 2] == 255));
        check("A dust puff is clear at its corner", Alpha(0, 0) == 0);
        // Worked out apart from the engine, from the three discs.
        check("The three discs of a dust puff overlap softly",
            Alpha(15, 16) == 153 && Alpha(11, 12) == 157 && Alpha(21, 18) == 145 && Alpha(15, 3) == 11 && Alpha(28, 16) == 19);

        const float alpha = .7f;
        var right = new Vector3(MathF.Sin(alpha), 0, -MathF.Cos(alpha));
        var down = WorldDustPuff.Facing(alpha, 0);
        check("A dust puff seen from straight above still has a side",
            Vector3.Distance(Vector3.Transform(Vector3.UnitZ, down), Vector3.UnitY) < 1e-4f &&
            Vector3.Distance(Vector3.Transform(Vector3.UnitX, down), right) < 1e-4f);
        var level = WorldDustPuff.Facing(alpha, MathF.PI / 2);
        check("A dust puff seen from the side stands upright",
            Vector3.Distance(Vector3.Transform(Vector3.UnitY, level), Vector3.UnitY) < 1e-4f);
    }
}
