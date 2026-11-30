using Ultima.Terrain;

internal static class WorldRemoteSpawnChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Remote avatars wait in rows of five, 1.5 m apart, stacked southward from z = -2",
            WorldRemoteSpawn.Slot(0) == (-3, -2) && WorldRemoteSpawn.Slot(2) == (0, -2) &&
            WorldRemoteSpawn.Slot(4) == (3, -2) && WorldRemoteSpawn.Slot(5) == (-3, -4) && WorldRemoteSpawn.Slot(12) == (0, -6));

        check("Outdoor remote targets stay within the world half size and authored scenes keep theirs",
            WorldRemoteSpawn.Target(60, -70, 48) == (48, -48) && WorldRemoteSpawn.Target(10, -5, 48) == (10, -5) &&
            WorldRemoteSpawn.Target(60, -70, double.NaN) == (60, -70));

        check("Map cells are 4 m, shared with the server, and round halves to even",
            TerrainMapGrid.CellSize == 4 && TerrainMapGrid.CellOf(6, -2) == (2, 0) && TerrainMapGrid.CellOf(10, 9.9) == (2, 2) &&
            TerrainMapGrid.CellCenter(3, -2) == (12, -8));
    }
}
