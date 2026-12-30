using System.Numerics;
using Ultima.Terrain;

internal static class WorldDepositShapeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var kinds = Enumerable.Range(0, WorldDepositShape.Kinds).ToArray();
        check("Only the groundwater of a dig lets light through and shines", kinds.All(kind =>
            WorldDepositShape.Color(kind).W < 1 == (kind == WorldDepositShape.Water) &&
            WorldDepositShape.Roughness(kind) < .5f == (kind == WorldDepositShape.Water)));

        var (side, front, rise, sink) = WorldDepositShape.Lump(.7f, .2f);
        check("A deposit is longer than wide, lies level and rises more than it sinks",
            Near(side.Length(), .26f) && Near(front.Length(), .1872f) && Near(Vector3.Dot(side, front), 0) &&
            side.Y == 0 && front.Y == 0 && Near(rise, .148f) && Near(sink, .12f));
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 1e-5f;
}
