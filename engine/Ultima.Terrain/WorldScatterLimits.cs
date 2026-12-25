namespace Ultima.Terrain;

/// <summary>
/// Where one kind of scatter may place its copies and at which size: lengths in metres, slope as the terrain reports it.
/// For loose stones the scales are the span of the stone in metres, not a factor.
/// </summary>
internal sealed record WorldScatterLimits(double Count, double MinRadius, double MaxAltitude, double MaxSlope,
    double MinScale, double MaxScale, double Sink);
