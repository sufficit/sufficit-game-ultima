using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// One scatter of the garden: every copy the engine placed, the instance list currently drawn (copies inside a carve
/// or already collected are left out) and the resource id of each copy, as the Babylon.js game names them.
/// </summary>
internal sealed class GraphicsScatterSet(string idPrefix, string asset, Vector3[] translations, Quaternion[] rotations, Vector3[] scales)
{
    /// <summary>Catalog asset or model the copies are, for the resource label.</summary>
    internal string Asset { get; } = asset;

    internal NodeInstances Current { get; private set; } = new(translations, rotations, scales);

    /// <summary>Copies left out of <see cref="Current"/>.</summary>
    internal int Hidden { get; private set; }

    private int[] _drawn = Enumerable.Range(0, translations.Length).ToArray();

    /// <summary>The resource id of the drawn instance at <paramref name="index"/> of <see cref="Current"/>.</summary>
    internal string ResourceId(int index) => idPrefix + _drawn[index];

    /// <summary>Rebuilds the drawn list; returns whether it changed. hidden receives a copy's engine x, z and resource id.</summary>
    internal bool Refresh(Func<double, double, string, bool> hidden)
    {
        var drawn = Enumerable.Range(0, translations.Length)
            .Where(i => !hidden(translations[i].X, -translations[i].Z, idPrefix + i)).ToArray();
        if (drawn.AsSpan().SequenceEqual(_drawn)) return false;
        _drawn = drawn;
        Hidden = translations.Length - drawn.Length;
        Current = new NodeInstances(Array.ConvertAll(drawn, i => translations[i]), Array.ConvertAll(drawn, i => rotations[i]), Array.ConvertAll(drawn, i => scales[i]));
        return true;
    }
}
