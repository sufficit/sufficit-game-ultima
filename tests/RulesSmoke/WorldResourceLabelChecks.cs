using Ultima.Terrain;

/// <summary>Item names of collected garden objects (WorldResourceLabels), shared by both renderers.</summary>
internal static class WorldResourceLabelChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A fallen log gives its item name", WorldResourceLabels.Label("prop.log") == "Tronco caído");
        check("Both boulder assets give stone", WorldResourceLabels.Label("rock.boulder") == "Pedra" && WorldResourceLabels.Label("rock.boulder2") == "Pedra");
        check("An unknown asset keeps its id as the item name", WorldResourceLabels.Label("prop.unknown") == "prop.unknown");
    }
}
