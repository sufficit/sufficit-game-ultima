using System.Numerics;
using Ultima.Terrain;

// How a joint turns to its goal is decided with no scene, page or graphics card.
internal static class WorldJointTurnChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Turns(Vector3 from, Vector3 to, bool flip) => WorldJointTurn.Between(from, to, flip) is { } turn &&
            Vector3.Distance(Vector3.Transform(Vector3.Normalize(from), turn), Vector3.Normalize(to)) < 1e-4f;

        check("A joint turns to its goal whatever the distances",
            Turns(new(0, -2, 0), new(.3f, -.1f, .7f), true) && Turns(new(0, -2, 0), new(.3f, -.1f, .7f), false));
        check("A joint already at its goal stays", WorldJointTurn.Between(Vector3.UnitY, Vector3.UnitY * 3, true) == Quaternion.Identity);
        check("A leg turns halfway round to an opposite goal", Turns(Vector3.UnitY, -Vector3.UnitY, true) && Turns(Vector3.UnitX, -Vector3.UnitX, true));
        check("An arm stays when its goal is opposite", WorldJointTurn.Between(Vector3.UnitY, -Vector3.UnitY, false) is null);
        check("Without a direction there is no turn", WorldJointTurn.Between(Vector3.Zero, Vector3.UnitY, true) is null &&
            WorldJointTurn.Between(Vector3.UnitY, Vector3.Zero, false) is null);
    }
}
