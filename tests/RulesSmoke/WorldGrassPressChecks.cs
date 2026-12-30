using Ultima.Terrain;

// The grass bends under a shoe and rises again with no scene, page or graphics card.
internal static class WorldGrassPressChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const int capacity = 4;
        var grass = new WorldGrassPress(capacity);
        var steps = grass.Steps;
        grass.Touch([2, 1.02, 3, 1, 0], 1);
        check("a shoe on the ground presses the grass where it stands",
            steps.Count == 1 && steps[0] == new WorldGrassStep(2, 1, 3, 1, 0, 1));
        grass.Touch([5, 1.2, 3, 1, 0], 1);
        grass.Touch([5, double.NaN, 3, 1, 0], 1);
        check("a lifted shoe does not press the grass", steps.Count == 1);
        grass.Advance(.8, 0);
        var faded = steps[0].Load;
        grass.Touch([2.02, 1.02, 3, 1, 0], 1);
        check("a planted shoe refreshes its own step", Math.Abs(faded - .5f) < 1e-4f && steps.Count == 1 && steps[0].Load == 1);
        grass.Touch([2.02, 1.055, 3, 1, 0], 1);
        check("a shoe leaving the ground does not lighten its step", steps.Count == 1 && steps[0].Load == 1);
        grass.Advance(1.7, 1);
        check("wet grass is still down when dry grass would have risen", steps.Count == 1);
        grass.Advance(1.7, 0);
        check("dry grass rises again", steps.Count == 0);
        for (var i = 0; i < capacity; i++) grass.Touch([i, 0, 0, 0, 1], 0);
        grass.Touch([50, 0, 0, 0, 1], 0);
        check("a new step does not replace one that weighs as much", steps.Count == capacity && !steps.Any(step => step.X == 50));
        grass.Advance(.4, 0);
        grass.Touch([100, 0, 0, 0, 1], 0);
        check("a new step replaces the weakest one when there is no room", steps.Count == capacity && steps.Any(step => step.X == 100));
        grass.Clear();
        check("switching the steps off lifts the grass", steps.Count == 0);
    }
}
