namespace Ultima.Terrain;

/// <summary>
/// What one game scatters over its map: the settings of each asset, in the layout of <see cref="WorldSceneryPlan"/>,
/// and the assets of the standard scenery style, in catalog order.
/// </summary>
internal sealed record WorldScenery(string[] Standard, Dictionary<string, double[]> Instances);
