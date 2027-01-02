namespace Ultima.Terrain;

/// <summary>The player's choices for the ground cover, and the distances and divisions that follow from them.</summary>
/// <param name="species">The body whose eyes see the grass.</param>
internal sealed class WorldCoverOptions(string species)
{
    private int _density = 50, _near = 100;
    private double[]? _values;

    /// <summary>The values of <see cref="WorldTerrainQuality.GrassValues"/>, worked out again only after a change.</summary>
    internal double[] Values => _values ??= WorldTerrainQuality.GrassValues(species, "dense", true, "", _density, _near, 100);

    /// <summary>
    /// Takes the choices of the menu. Returns whether the tiles already built must go: a new density changes the blades
    /// of every tile, while a new distance only changes which tiles are within reach.
    /// </summary>
    internal bool Choose(int density, int near)
    {
        if (_density == density && _near == near) return false;
        var rebuild = _density != density;
        (_density, _near, _values) = (density, near, null);
        return rebuild;
    }
}
