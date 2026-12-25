namespace Ultima.Terrain;

/// <summary>A ground height source sampled by traces, in metres.</summary>
internal interface ITerrainGround
{
    double Height(double x, double z);
}
