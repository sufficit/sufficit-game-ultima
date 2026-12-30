using System.Numerics;
using Ultima.Terrain;

// The look of a running job's mark is decided with no scene, page or graphics card.
internal static class WorldMapJobLookChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A job's ring keeps its size", WorldMapJob.RingDiameter == 3.2f && WorldMapJob.RingThickness == .2f);
        check("A job's ring keeps its amber glow", WorldMapJob.RingGlow == new Vector3(.95f, .62f, .12f));
        check("A job's line keeps its height and colour", WorldMapJob.LineTall == .4f && WorldMapJob.LineTone == 0xFFD27D);
        check("A job's ring fits inside its cell's mark", WorldMapJob.RingDiameter + WorldMapJob.RingThickness < WorldMapTile.Radius * 2);
    }
}
