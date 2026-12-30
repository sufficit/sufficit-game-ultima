using Ultima.Terrain;

// How dust moves, grows and fades is decided with no scene, page or graphics card.
internal static class WorldStepDustChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var dust = new WorldStepDust(2, 5, new Random(3));
        check("Still air has no dust", dust.Visible == 0 && dust.Level(0) == -1);
        dust.Configure(.5, 0);
        check("A stronger dust setting changes the steps", dust.Configure(1, 0) && Math.Abs(dust.Opacity(4) - .36f) < 1e-5f);
        check("The same setting changes nothing", !dust.Configure(1, 0));

        dust.Kick([1, 0, 2, 1, .2, -1]);
        var size = dust.Size(0);
        check("A new puff starts where the shoe was, at its strongest",
            dust.Visible == 1 && dust.Level(0) == 4 && dust.Position(0) == new System.Numerics.Vector3(1, 0, 2));
        dust.Advance(.35);
        var at = dust.Position(0);
        check("A puff drifts and is pulled down",
            Math.Abs(at.X - 1.35f) < 1e-4f && Math.Abs(at.Y - .05775f) < 1e-4f && Math.Abs(at.Z - 1.65f) < 1e-4f);
        check("Halfway through its life a puff is wider and fainter", dust.Size(0) > size && dust.Level(0) is 2 or 3);
        check("Turning dust off keeps the puffs in the air", !dust.Configure(0, 0) && dust.Visible == 1);
        dust.Advance(.4);
        check("A puff is gone at the end of its life", dust.Visible == 0 && dust.Level(0) == -1);

        dust.Configure(1, 0);
        dust.Kick([0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0]);
        check("Slot by slot, the oldest puff is replaced", dust.Visible == 2 && dust.Position(1).X == 2 && dust.Position(0).X == 1);
        dust.Clear();
        check("Clearing removes every puff at once", dust.Visible == 0);
    }
}
