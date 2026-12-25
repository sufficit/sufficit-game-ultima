using System.Text.Json;
using Ultima.Environments;
using Ultima.Terrain;

/// <summary>Each environment of the published catalog names its own mechanics.</summary>
internal static class EnvironmentMechanicsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var json = File.ReadAllText(Path.Combine(root, "src", "wwwroot", "environments.json"));
        var catalog = JsonSerializer.Deserialize(json, EnvironmentJson.Default.EnvironmentCatalog)!;
        EnvironmentDefinition Find(string id) => catalog.Environments.Single(environment => environment.Id == id);

        check("The published garden and office state the mechanics they had before the catalog named them",
            Find("garden").Mechanics == WorldGardenContent.Create().Mechanics &&
            Find("office").Mechanics == WorldRoomContent.Create().Mechanics);

        var stated = Find("office") with { Mechanics = new(Carry: true, Guide: false, Companion: true) };
        check("The mechanics an environment states survive the way to the scene",
            JsonSerializer.Deserialize(stated.MechanicsJson(), EnvironmentJson.Default.WorldMechanics) == stated.Mechanics);
        check("A mechanic left out is off, and an environment without mechanics sends nothing",
            JsonSerializer.Deserialize("{\"carry\":true}", EnvironmentJson.Default.WorldMechanics) == new WorldMechanics(true, false, false) &&
            (stated with { Mechanics = null }).MechanicsJson().Length == 0);
    }
}
