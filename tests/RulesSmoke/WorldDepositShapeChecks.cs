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

        // Kind, place, then radius for a deposit, or width and depth for water.
        double[] records = [0, 2, 1, 3, .4, .6, 2, 5, 1, -4, .2, 0];
        var (water, level) = WorldDepositShape.Triangles(records, WorldDepositShape.Water);
        check("The groundwater is one level sheet around its place, facing up",
            water.Length == 6 && level.All(normal => Near(normal.Y, 1)) && water.All(point =>
                Near(point.Y, 1) && Near(Math.Abs(point.X - 2), .2f) && Near(Math.Abs(point.Z - 3), .3f)));

        var center = new Vector3(5, 1, -4);
        var (iron, faces) = WorldDepositShape.Triangles(records, WorldDepositShape.Iron);
        check("A deposit is a closed lump of eight faces that look away from its place",
            iron.Length == 24 && faces.Length == 24 &&
            iron.Zip(faces).All(pair => Vector3.Dot(pair.First - center, pair.Second) > 0) &&
            Near(iron.Max(point => point.Y), 1.148f) && Near(iron.Min(point => point.Y), .88f) &&
            iron.GroupBy(point => point).Count() == 6);
        check("A kind the dig did not expose has no triangle",
            WorldDepositShape.Triangles(records, WorldDepositShape.Copper).Points.Length == 0);
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 1e-5f;
}
