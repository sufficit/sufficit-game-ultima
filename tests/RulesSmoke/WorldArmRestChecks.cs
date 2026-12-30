using System.Numerics;
using Ultima.Terrain;

// How the arms and the back rest on a load is decided with no scene, page or graphics card.
internal static class WorldArmRestChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-6;
        var (left, right) = (WorldPalmContact.ElbowPole(0, 0), WorldPalmContact.ElbowPole(1, 0));
        check("Elbows point outwards, each to its side", Near(left.X, -1) && Near(right.X, 1) && Near(left.Z, 0) && Near(right.Z, 0));
        check("Elbows point down", left.Y < 0 && right.Y < 0);
        var turned = WorldPalmContact.ElbowPole(1, Math.PI / 2);
        check("Elbows turn with the player", Near(turned.X, 0) && Near(turned.Z, -1));

        check("Without a bend the back stays upright", Vector3.Distance(WorldPalmContact.LeanAxis(0, 1.2), Vector3.UnitY) < 1e-6f);
        var ahead = WorldPalmContact.LeanAxis(.5f, 0);
        check("The back leans to where the player faces", ahead.Z > 0 && Near(ahead.X, 0) && ahead.Y is > 0 and < 1);
        check("Leaning keeps the length of the back", Near(WorldPalmContact.LeanAxis(.7f, 2.1).Length(), 1));
    }
}
