using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;

namespace Ultima.Environments;

public sealed record EnvironmentCatalog(string DefaultEnvironment, EnvironmentDefinition[] Environments, HumanoidProfile? PlayerBody = null)
{
    public static async Task<EnvironmentCatalog> LoadAsync(HttpClient http, CancellationToken token)
    {
        var catalog = await http.GetFromJsonAsync("environments.json", EnvironmentJson.Default.EnvironmentCatalog, token);
        if (catalog?.Environments is not { Length: >= 1 and <= 100 } ||
            catalog.Environments.Any(environment => environment is null || !environment.IsValid()) ||
            catalog.Environments.Select(environment => environment.Id).Distinct().Count() != catalog.Environments.Length ||
            !catalog.Environments.Any(environment => environment.Id == catalog.DefaultEnvironment && environment.Terrain is not null))
            throw new InvalidDataException("Invalid environment catalog.");
        try { _ = Humanoid.ResolveBody(catalog.PlayerBody); }
        catch (ArgumentException error) { throw new InvalidDataException("Invalid player body profile.", error); }
        return catalog;
    }
}
