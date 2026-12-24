using Sufficit.Graphics.Effects;
using Ultima.Terrain.Graphics;

internal static class GraphicsGrassPressChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var list = new List<GroundPress>();
        var grass = new GraphicsGrassPress(list);
        grass.Touch([2, 1.02, 3, 1, 0], 1);
        check("A shoe on the ground presses the grass at its mirrored place, pointing east",
            list.Count == 1 && list[0].Load == 1 && list[0].Position == new System.Numerics.Vector3(2, 1, -3) &&
            Math.Abs(list[0].Heading - MathF.PI / 2) < 1e-5f);
        grass.Touch([5, 1.2, 3, 1, 0], 1);
        grass.Touch([5, double.NaN, 3, 1, 0], 1);
        check("A lifted shoe does not press the grass", list.Count == 1);
        grass.Advance(.8, 0);
        var faded = list[0].Load;
        grass.Touch([2.02, 1.02, 3, 1, 0], 1);
        check("A planted shoe refreshes its own press", Math.Abs(faded - .5f) < 1e-4f && list.Count == 1 && list[0].Load == 1);
        grass.Advance(1.7, 1);
        check("Wet grass is still down when dry grass would have risen", list.Count == 1);
        grass.Advance(1.7, 0);
        check("Dry grass rises again", list.Count == 0);
        for (var i = 0; i < GroundPress.Max; i++) grass.Touch([i, 0, 0, 0, 1], 0);
        grass.Advance(.4, 0);
        grass.Touch([100, 0, 0, 0, 1], 0);
        check("A new step replaces the weakest press when the renderer's list is full",
            list.Count == GroundPress.Max && list.Any(p => p.Position.X == 100));
        grass.Clear();
        check("Switching the steps off lifts the grass", list.Count == 0);
    }
}
