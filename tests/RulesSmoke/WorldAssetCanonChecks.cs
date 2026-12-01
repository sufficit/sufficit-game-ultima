using Ultima.Terrain;

internal static class WorldAssetCanonChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var canon = WorldAssetCanon.Normalize(1.9, -1, 2, -3, 3, 4, 1);
        check("Assets scale to their canonical size with the base centred on the origin",
            WorldAssetCanon.Size("rock.boulder2") == 1.9 && WorldAssetCanon.Size("unknown") == 1 &&
            Math.Abs(canon[0] - 1.9 / 4) < 1e-12 && Math.Abs(canon[1] + 1 * canon[0]) < 1e-12 &&
            Math.Abs(canon[2] + 2 * canon[0]) < 1e-12 && Math.Abs(canon[3] - 1 * canon[0]) < 1e-12);
    }
}
