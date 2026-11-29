// Proves that the player physics on Sufficit.Graphics.Physics reproduces the results of the
// former in-game implementation. Float rounding differs by at most a few 1e-7.
internal static class PhysicsPackageChecks
{
    private const double Tolerance = 1e-5;

    internal static void Run(Action<string, bool> check)
    {
        check("Package center of mass matches the former in-game result",
            Matches(PhysicsPackageScenarios.CenterOfMass(), PhysicsPackageGolden.CenterOfMass));
        check("Package balance controller matches former sway, stumble and fall outcomes",
            Matches(PhysicsPackageScenarios.Balance(), PhysicsPackageGolden.Balance));
        check("Package pendulums match the former trunk, head and arm lag",
            Matches(PhysicsPackageScenarios.LimbPendulums(), PhysicsPackageGolden.LimbPendulums));
        check("Package stepper keeps the former ankle swing",
            Matches(PhysicsPackageScenarios.AnkleSwing(), PhysicsPackageGolden.AnkleSwing));
    }

    private static bool Matches(double[] actual, double[] expected)
    {
        if (actual.Length != expected.Length) return false;
        for (var i = 0; i < actual.Length; i++)
            if (!(Math.Abs(actual[i] - expected[i]) <= Tolerance)) return false;
        return true;
    }
}
