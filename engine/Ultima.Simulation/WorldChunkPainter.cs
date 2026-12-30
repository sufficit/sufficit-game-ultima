namespace Ultima.Terrain;

/// <summary>
/// Paints one ground chunk over several frames: its heights first, then its colours and last the weights of its tiles.
/// Whoever edits the ground discards the chunk in progress.
/// </summary>
internal sealed class WorldChunkPainter
{
    /// <summary>
    /// Samples across the 32 m chunk (0.25 m each) and the border sampled from the neighbours, so edges match.
    /// </summary>
    internal const int Samples = 128, Gutter = 4, Side = Samples + 2 * Gutter;

    /// <summary>What a frame spends on the ground, in the order of <see cref="PartNames"/>.</summary>
    internal const int WindowPart = 0, StartPart = 1, HeightsPart = 2, ColoursPart = 3, BlendPart = 4, BuildPart = 5;

    internal static readonly string[] PartNames = ["window", "start", "heights", "colours", "blend", "build"];

    // 136 rows of colour take 17 frames where they are cheap, 67 rows of heights take nine (the fine samples around
    // excavations some more); a frame stops at the time limit where they are not, or on a slow machine.
    // The tile weights take eight frames.
    private const int HeightRows = 8, ColourRows = 8, BlendRows = 17;
    private const double Milliseconds = 4;

    private TerrainPalette.Raster? _raster;
    private TerrainMesh.Heights? _heights;
    private TerrainGroundBlend? _blend;
    private bool _tiles, _lawn;

    /// <summary>The chunk in progress, or null.</summary>
    internal (int X, int Z)? Chunk => _raster is null ? null : (_raster.X, _raster.Z);

    /// <summary>Whether a chunk with these planes shows the stone grain: it was dug and the lawn tile covers the rest.</summary>
    internal static bool HasGrain(byte[] planes, bool lawn) => lawn && TerrainGroundSplat.HasCuts(planes, Side);

    /// <summary>Starts a chunk, dropping the one in progress.</summary>
    internal void Start(WorldGround ground, (int X, int Z) chunk, bool tiles, bool lawn, WorldFrameParts parts)
    {
        _raster = new(ground.Palette, chunk.X, chunk.Z, Samples, Gutter, tiles);
        _heights = new(ground.Surface, chunk.X, chunk.Z);
        _blend = null;
        (_tiles, _lawn) = (tiles, lawn);
        parts.Mark(StartPart);
    }

    /// <summary>Drops the chunk in progress.</summary>
    internal void Discard() => (_raster, _heights, _blend) = (null, null, null);

    /// <summary>One frame of the chunk in progress; returns its paint once complete.</summary>
    internal WorldChunkPaint? Advance(WorldFrameParts parts)
    {
        if (_raster is null || _heights is null) return null;
        if (!_heights.Ready)
        {
            _heights.Advance(HeightRows, Milliseconds);
            parts.Mark(HeightsPart);
            return null;
        }
        var coloured = _raster.Advance(ColourRows, Milliseconds);
        parts.Mark(ColoursPart);
        if (!coloured) return null;
        if (_tiles)
        {
            if (_blend is null)
            {
                _blend = new(_raster.Data, Side, _lawn, HasGrain(_raster.Data, _lawn));
                parts.Mark(BlendPart);
                return null;
            }
            var blended = _blend.Advance(BlendRows);
            parts.Mark(BlendPart);
            if (!blended) return null;
        }
        var paint = new WorldChunkPaint(_raster.Data, _blend, _heights);
        Discard();
        return paint;
    }
}
