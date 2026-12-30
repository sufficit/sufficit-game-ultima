using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// An object of the map already standing in the garden, ready for a view to draw. <paramref name="Source"/> is its
/// model and <paramref name="Canon"/> what brings that model to its world size (WorldAssetCanon); a garden lantern has
/// neither, since each view builds it from WorldLanternShape.
/// </summary>
internal sealed record WorldPlacementModel(WorldPlacementRequest Request, WorldPlacedObject Placed, int Tint, Scene? Source, double[]? Canon);
