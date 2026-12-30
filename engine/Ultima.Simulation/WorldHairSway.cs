using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How loose hair leans with the wind, sags with water and flutters, in metres of the head's own space.</summary>
public sealed class WorldHairSway
{
    private Vector3 _lean;
    private float _wet;
    private float _gust;
    private double _time;

    /// <summary>The offset of a fully free tip.</summary>
    public Vector3 Bend { get; private set; }

    /// <summary>How far wet locks draw together sideways.</summary>
    public float Clump { get; private set; }

    /// <summary>Follows the wind, given in the head's space; wet hair answers more slowly.</summary>
    public void Advance(double time, double delta, Vector3 wind, float wet)
    {
        (_time, _wet) = (time, wet);
        wind = Vector3.Clamp(wind, new(-1), new(1));
        _lean = Vector3.Lerp(_lean, wind, (float)(1 - Math.Exp(-delta * (8 - wet * 3))));
        _gust = Math.Min(1, new Vector2(_lean.X, _lean.Z).Length());
        var bend = .027f * (1 - .5f * wet);
        Bend = new Vector3(_lean.X * bend, -.013f * wet, _lean.Z * bend);
        Clump = .018f * wet;
    }

    /// <summary>The flutter of one group of locks out of <paramref name="phases"/>.</summary>
    public Vector3 Flutter(int phase, int phases)
    {
        var flutter = MathF.Sin((float)(_time * 6.5 % Math.Tau) + MathF.Tau * phase / phases) *
            (.0011f + .004f * _gust) * (1 - .78f * _wet);
        return flutter * new Vector3(1, 0, .34f);
    }
}
