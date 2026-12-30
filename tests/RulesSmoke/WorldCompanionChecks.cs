using Ultima.Terrain;

// The companion walks, stops and listens with no scene, page or graphics card.
internal static class WorldCompanionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const double delta = .05;
        var ground = new WorldGround(authored: true);
        var session = new PlayerSession();
        var companion = new WorldCompanion();
        double FromHome() => double.Hypot(companion.X - WorldCompanion.HomeX, companion.Z - WorldCompanion.HomeZ);
        double[] Frame(bool talking, double x, double z) =>
            companion.Advance(session, ground, talking, x, z, 0, 0, 0, 0, delta, 8);

        check("The companion starts on its patrol circle", Math.Abs(FromHome() - PlayerCompanionMotion.PatrolRadius) < 1e-9);
        companion.Stand(ground);
        var floor = ground.Surface.Height(companion.X, companion.Z) + PlayerSimulation.StandGap;
        check("The companion stands on the ground", Math.Abs(companion.Y - floor) < 1e-9);

        var (startX, startZ) = (companion.X, companion.Z);
        Frame(false, 0, 0);
        check("The companion walks around its home",
            (companion.X, companion.Z) != (startX, startZ) && Math.Abs(FromHome() - PlayerCompanionMotion.PatrolRadius) < 1e-9);
        companion.Rest(double.NaN, ground);
        floor = ground.Surface.Height(companion.X, companion.Z) + PlayerSimulation.StandGap;
        check("A walking companion without solved feet takes the ground's height", Math.Abs(companion.Y - floor) < 1e-9);

        var (x, z) = (companion.X, companion.Z);
        for (var i = 0; i < 200; i++) Frame(true, x - 2, z);
        check("A listening companion stays in place", (companion.X, companion.Z) == (x, z));
        check("A listening companion faces the player", Math.Abs(Math.IEEERemainder(companion.Yaw + Math.PI / 2, Math.Tau)) < .01);
        companion.Rest(3, ground);
        companion.Rest(double.NaN, ground);
        check("A listening companion keeps the height of its feet", companion.Y == 3);

        Frame(false, 0, 0);
        check("The companion resumes its patrol after the talk",
            (companion.X, companion.Z) != (x, z) && double.Hypot(companion.X - x, companion.Z - z) < .2);
    }
}
