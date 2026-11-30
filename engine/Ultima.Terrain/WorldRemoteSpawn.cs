namespace Ultima.Terrain;

// Where remote players appear before their first pose arrives, and how far their targets may go.
internal static class WorldRemoteSpawn
{
    internal const int Columns = 5;
    internal const double ColumnSpacing = 1.5;
    internal const double RowSpacing = 2;
    internal const double FirstRowZ = -2;

    // Rows of five avatars, 1.5 m apart, centred on x = 0 and stacked southward from z = -2.
    internal static (double X, double Z) Slot(int serial) =>
        ((serial % Columns - Columns / 2) * ColumnSpacing, FirstRowZ - serial / Columns * RowSpacing);

    // Outdoor targets stay within the world half size; a NaN limit (authored scene) leaves them as they are.
    internal static (double X, double Z) Target(double x, double z, double limit) =>
        double.IsNaN(limit) ? (x, z) : (Math.Clamp(x, -limit, limit), Math.Clamp(z, -limit, limit));
}
