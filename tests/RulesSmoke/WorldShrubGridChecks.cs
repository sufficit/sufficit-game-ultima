using System.Numerics;
using Ultima.Terrain;

// How a shrub's leaves follow the grid that bends it is decided with no scene, page or graphics card.
internal static class WorldShrubGridChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // One metre between points.
        var grid = new WorldShrubGrid(new(-2, 0, -2), new(2, 1, 2));
        check("The shrub grid spans the model", grid.At(0) == (-2, -2) && grid.At(WorldShrubGrid.Root - 1) == (2, 2));
        check("The shrub grid runs along X first", grid.At(1) == (-1, -2) && grid.At(WorldShrubGrid.Side) == (-2, -1));

        var (a, b, c, shares) = grid.Follow(new(-1.25f, 1, -1.75f));
        check("A leaf follows the three points around its stem", (a, b, c) == (0, 1, 6));
        check("The nearest points move a leaf the most", Vector4.Distance(shares, new(.25f, .5f, .25f, 0)) < 1e-5f);
        check("Across the diagonal a leaf follows the other corner", grid.Follow(new(-1.75f, 1, -1.25f)).B == WorldShrubGrid.Side);
        check("The foot of a stem stays with the root", grid.Follow(new(.3f, 0, .4f)).Shares == new Vector4(0, 0, 0, 1));

        var edge = grid.Follow(new(9, 1, 9));
        check("A leaf past the edge follows the last point",
            edge.C == WorldShrubGrid.Root - 1 && Vector4.Distance(edge.Shares, new(0, 0, 1, 0)) < 1e-5f);
        var flat = new WorldShrubGrid(Vector3.Zero, Vector3.Zero).Follow(Vector3.Zero).Shares;
        check("A model without width still gives whole shares", Math.Abs(flat.X + flat.Y + flat.Z + flat.W - 1) < 1e-5f);
    }
}
