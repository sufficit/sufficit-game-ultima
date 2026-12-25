using Microsoft.AspNetCore.Components;
using Ultima.Environments;
using Ultima.Models.Core;

namespace Ultima.Pages;

public partial class Index
{
    [SupplyParameterFromQuery(Name = "world")] private string? TerrainEnvironmentId { get; set; }

    private void OpenEnvironments() =>
        Navigation.NavigateTo("environments" + new Uri(Navigation.Uri).Query, forceLoad: true);

    // Null when the environment is an authored scene: its own page opens instead of the terrain.
    private async Task<(EnvironmentDefinition Environment, HumanoidProfile? Profile)?> LoadTerrainAsync()
    {
        var catalog = await EnvironmentCatalog.LoadAsync(Http, _browserLifetime.Token);
        var requested = TerrainEnvironmentId ?? catalog.DefaultEnvironment;
        var environment = catalog.Environments.FirstOrDefault(environment => environment.Id == requested)
            ?? throw new InvalidDataException("Environment unavailable.");
        if (environment.Terrain is null)
        {
            var scene = Navigation.GetUriWithQueryParameters(new Dictionary<string, object?> { ["world"] = null, ["id"] = environment.Id });
            Navigation.NavigateTo("environments" + new Uri(scene).Query, forceLoad: true, replace: true);
            return null;
        }

        return (environment, await Live.LoadCharacterBodyAsync(_browserLifetime.Token) ?? catalog.PlayerBody);
    }
}
