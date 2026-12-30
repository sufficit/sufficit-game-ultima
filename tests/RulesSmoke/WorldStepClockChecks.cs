using Ultima.Terrain;

// How often the shoes are looked at is decided with no scene, page or graphics card.
internal static class WorldStepClockChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var clock = new WorldStepClock();
        check("A short frame does not look at the shoes", clock.Advance(.03) == 0);
        check("The next look covers every frame since the last one", clock.Advance(.03) == .06);
        check("A look starts the wait again", clock.Advance(.03) == 0);
        check("A frame as long as the interval looks at once", new WorldStepClock().Advance(WorldStepClock.Interval) == WorldStepClock.Interval);
    }
}
