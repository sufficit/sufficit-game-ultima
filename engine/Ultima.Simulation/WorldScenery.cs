namespace Ultima.Terrain;

/// <summary>
/// What one game scatters over its map: the settings of each asset, in the layout of <see cref="WorldSceneryPlan"/>,
/// the assets of the standard scenery style, in catalog order, and the limits of the pines (with their attempt budget),
/// of the loose stones and of the items placed from the workshop.
/// </summary>
internal sealed record WorldScenery(string[] Standard, Dictionary<string, double[]> Instances, WorldScatterLimits Pines,
    double PineAttempts, WorldScatterLimits LooseStones, WorldScatterLimits Workshop);
