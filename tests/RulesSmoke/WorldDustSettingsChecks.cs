using Ultima.Terrain;

/// <summary>How the player's dust settings are read.</summary>
internal static class WorldDustSettingsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Dust settings keep the values the player chose",
            WorldDustSettings.Read("""{"intensity":0.5,"spread":1.25,"variation":0}""") == new WorldDustSettings(.5, 1.25, 0));
        check("Dust settings stay within their limits",
            WorldDustSettings.Read("""{"intensity":4,"spread":9,"variation":-1}""") == new WorldDustSettings(1, 1.5, 0));
        check("A missing or invalid dust setting is the default",
            WorldDustSettings.Read("""{"intensity":"high","spread":null}""") == WorldDustSettings.Standard &&
            WorldDustSettings.Read("null") == WorldDustSettings.Standard);
    }
}
