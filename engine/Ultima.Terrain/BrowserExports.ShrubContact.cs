using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly List<WorldShrubContact> ShrubContacts = [];

    // One contact tracker per shrub prototype; returns its id.
    [JSExport]
    internal static int CreateShrubContact()
    {
        ShrubContacts.Add(new WorldShrubContact());
        return ShrubContacts.Count - 1;
    }

    // See WorldShrubContact.Update: returns [shrub index, x, z, pressure, phase] per shrub with a contact state.
    [JSExport]
    internal static double[] UpdateShrubContacts(int contact, double[] actors, double[] shrubs, double extentX, double extentY,
        double extentZ, double dt) => ShrubContacts[contact].Update(actors, shrubs, extentX, extentY, extentZ, dt);

    // See WorldShrubContact.LeafAnchors; positions [x, y, z] and UVs [u, v] per vertex.
    [JSExport]
    internal static double[] ShrubLeafAnchors(double[] positions, double[] uvs, int[] triangles) =>
        Array.ConvertAll(WorldShrubContact.LeafAnchors(positions, uvs, triangles), value => (double)value);
}
