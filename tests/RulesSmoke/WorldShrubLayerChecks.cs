using Ultima.Terrain;

internal static class WorldShrubLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var set = new WorldScatterSet("bush:", "scenery.bush", [new(0, 0, 0), new(.4f, 0, 0)], [], []);
        var touch = new WorldShrubTouch(set, new(.5f, .35f, .5f), 1);
        var told = new List<string>();
        var layer = new WorldShrubLayer(1, (copy, bent) => told.Add($"copy {copy} {bent}"), (slot, shown) => told.Add($"double {slot} {shown}"));
        double[] body = [-.1, 0, 0];
        void Step(Func<int, bool> held)
        {
            told.Clear();
            touch.Advance(.05, body, held);
            layer.Show(touch);
        }

        layer.Show(touch);
        check("Upright shrubs change no double", told.Count == 0);
        Step(_ => false);
        check("A touched shrub gives its place to a double", told.SequenceEqual(["copy 0 True", "double 0 True"]));
        Step(_ => false);
        check("A shrub that stays bent is not told again", told.Count == 0);
        Step(copy => copy == 0);
        check("A double passes from one shrub to the next without hiding", told.SequenceEqual(["copy 0 False", "copy 1 True"]));
        told.Clear();
        touch.Clear();
        layer.Show(touch);
        check("A shrub that stands up hides its double", told.SequenceEqual(["copy 1 False", "double 0 False"]));
    }
}
