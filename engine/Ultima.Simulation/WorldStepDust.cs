using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The puffs of dust in the air: how long each lasts, how it moves, grows and fades. A fixed pool, reused oldest first;
/// after construction it reserves no memory. WorldFootsteps decides where dust rises.
/// </summary>
internal sealed class WorldStepDust
{
    private const float Gravity = .10f;
    private readonly int _capacity, _levels;
    private readonly Random _random;
    private readonly Vector3[] _position, _velocity;
    private readonly float[] _age, _life, _alpha, _startSize, _endSize;
    private float _faintest, _strongest, _shortestLife, _longestLife;
    private int _cursor;

    /// <param name="capacity">Most puffs at once.</param>
    /// <param name="levels">Steps of opacity the view can draw.</param>
    /// <param name="random">Varies the puffs.</param>
    internal WorldStepDust(int capacity, int levels, Random random)
    {
        (_capacity, _levels, _random) = (capacity, levels, random);
        (_position, _velocity) = (new Vector3[capacity], new Vector3[capacity]);
        (_age, _life, _alpha) = (new float[capacity], new float[capacity], new float[capacity]);
        (_startSize, _endSize) = (new float[capacity], new float[capacity]);
        Configure(WorldFootsteps.DefaultIntensity, WorldFootsteps.DefaultVariation);
    }

    /// <summary>How many puffs are in the air.</summary>
    internal int Visible
    {
        get
        {
            var count = 0;
            foreach (var life in _life) if (life > 0) count++;
            return count;
        }
    }

    /// <summary>Sets how opaque and how varied the next puffs are. Returns whether the opacity of the steps changed.</summary>
    internal bool Configure(double intensity, double variation)
    {
        var alpha = .36f * (float)intensity;
        var varied = (float)variation;
        (_shortestLife, _longestLife) = (.70f - .27f * varied, .70f + .42f * varied);
        // Without dust nothing new rises; the puffs in the air keep their shades until they fade.
        if (alpha <= 0) return false;
        _faintest = alpha * (1 - .40f * varied);
        var strongest = alpha * (1 + .40f * varied);
        if (strongest == _strongest) return false;
        _strongest = strongest;
        return true;
    }

    /// <summary>The opacity of one step, from 0 (faintest).</summary>
    internal float Opacity(int level) => _strongest * (level + 1) / _levels;

    /// <summary>Starts puffs: x, y, z and the velocity dx, dy, dz of each.</summary>
    internal void Kick(ReadOnlySpan<double> particles)
    {
        for (var i = 0; i + 5 < particles.Length; i += 6)
        {
            var slot = _cursor;
            _cursor = (_cursor + 1) % _capacity;
            _position[slot] = new((float)particles[i], (float)particles[i + 1], (float)particles[i + 2]);
            _velocity[slot] = new((float)particles[i + 3], (float)particles[i + 4], (float)particles[i + 5]);
            _age[slot] = 0;
            _life[slot] = Between(_shortestLife, _longestLife);
            _alpha[slot] = Between(_faintest, _strongest);
            _startSize[slot] = Between(.15f, .22f);
            _endSize[slot] = Between(.30f, .48f);
        }
    }

    /// <summary>Moves and ages the puffs; the ones past their life are gone.</summary>
    internal void Advance(double delta)
    {
        var step = (float)delta;
        for (var i = 0; i < _capacity; i++)
        {
            if (_life[i] <= 0) continue;
            _age[i] += step;
            if (_age[i] >= _life[i])
            {
                _life[i] = 0;
                continue;
            }
            _velocity[i].Y -= Gravity * step;
            _position[i] += _velocity[i] * step;
        }
    }

    /// <summary>Removes every puff at once.</summary>
    internal void Clear() => Array.Clear(_life);

    /// <summary>The opacity step to draw, from 0 (faintest), or -1 when the puff is gone.</summary>
    internal int Level(int slot) => _life[slot] > 0
        ? Math.Clamp((int)MathF.Ceiling(_alpha[slot] * (1 - Progress(slot)) / _strongest * _levels) - 1, 0, _levels - 1) : -1;

    /// <summary>Where a puff in the air is.</summary>
    internal Vector3 Position(int slot) => _position[slot];

    /// <summary>How wide a puff in the air is.</summary>
    internal float Size(int slot) => float.Lerp(_startSize[slot], _endSize[slot], Progress(slot));

    private float Progress(int slot) => _age[slot] / _life[slot];

    private float Between(float low, float high) => float.Lerp(low, high, _random.NextSingle());
}
