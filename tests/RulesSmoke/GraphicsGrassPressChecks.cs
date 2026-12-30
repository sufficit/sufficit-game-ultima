using Sufficit.Graphics.Effects;
using Ultima.Terrain.Graphics;

internal static class GraphicsGrassPressChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var list = new List<GroundPress>();
        var grass = new GraphicsGrassPress(list);
        grass.Touch([2, 1.02, 3, 1, 0], 1);
        grass.Show();
        check("A shoe on the ground presses the grass at its mirrored place, pointing east",
            list.Count == 1 && list[0].Load == 1 && list[0].Position == new System.Numerics.Vector3(2, 1, -3) &&
            Math.Abs(list[0].Heading - MathF.PI / 2) < 1e-5f);
        grass.Advance(.8, 0);
        grass.Show();
        check("The renderer sees the grass rising, one press per step", list.Count == 1 && Math.Abs(list[0].Load - .5f) < 1e-4f);
        for (var i = 0; i <= GroundPress.Max; i++) grass.Touch([10 + i, 0, 0, 0, 1], 0);
        grass.Show();
        check("The renderer never receives more presses than it draws", list.Count == GroundPress.Max);
        grass.Clear();
        check("Switching the steps off lifts the grass", list.Count == 0);
    }
}
