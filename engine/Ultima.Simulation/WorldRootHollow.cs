namespace Ultima.Terrain;

/// <summary>The bare soil an uprooted plant left: its place in engine axes, its radius and since when, in world milliseconds.</summary>
internal readonly record struct WorldRootHollow(double X, double Y, double Z, double Radius, double SinceMs);
