namespace Ultima.Terrain;

/// <summary>
/// The weights of <see cref="TerrainGroundSplat"/>, worked out some rows at a time so that one
/// chunk can be spread over several frames.
/// The planes must be complete and must not change in between.
/// </summary>
internal sealed class TerrainGroundBlend(byte[] planes, int samples, bool lawn, bool grain)
{
    private int _row;

    internal bool Grain => grain;
    internal byte[] Data { get; } = new byte[samples * samples * 4];

    // Returns whether every row is done.
    internal bool Advance(int rows)
    {
        var last = _row + Math.Min(rows, samples - _row);
        TerrainGroundSplat.WeighRows(planes, Data, samples, lawn, grain, _row, last);
        _row = last;
        return _row == samples;
    }
}
