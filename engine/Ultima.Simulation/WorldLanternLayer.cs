namespace Ultima.Terrain;

/// <summary>
/// The lanterns standing in the world. It keeps what the view drew for each one and decides every frame which shine and
/// how strongly; the view only draws them and shows the result.
/// </summary>
/// <param name="show">Shows a lantern lit or unlit, with this strength of light in candela.</param>
internal sealed class WorldLanternLayer<T>(Action<T, bool, float> show) where T : class
{
    private readonly List<(WorldLantern State, T Drawn)> _all = [];

    /// <summary>Every lantern with what the view drew for it.</summary>
    internal IReadOnlyList<(WorldLantern State, T Drawn)> All => _all;

    /// <summary>How many lanterns give light now.</summary>
    internal int Lit => _all.Count(lantern => lantern.State.Candela > 0);

    /// <summary>Takes in a lantern the view drew; it stays as drawn until the next frame.</summary>
    internal void Add(WorldLantern state, T drawn) => _all.Add((state, drawn));

    /// <summary>Forgets every lantern; the view removes them with the objects they belong to.</summary>
    internal void Clear() => _all.Clear();

    /// <summary>Decides the light of every lantern for this frame (<see cref="WorldLantern.Advance"/>) and shows it.</summary>
    internal void Advance(bool allowed, float night, float dayRatio, double daylight, ReadOnlySpan<double> avatars)
    {
        foreach (var (state, drawn) in _all)
        {
            state.Advance(allowed, night, dayRatio, daylight, avatars);
            show(drawn, state.Shines, state.Candela);
        }
    }
}
