using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Flowers shed by one kind of tree: a fixed pool, reused oldest first. A flower drifts partly with the world wind while
/// it falls, rests where it lands for a while and then shrinks away. Any view can draw them.
/// </summary>
internal sealed class WorldFallingFlowers(int capacity, Random? random = null)
{
    // Seconds on the ground at full size, then shrinking. Drift is the share of the wind a flower follows.
    internal const float Rest = 90, Fade = 8, Drift = .45f;
    internal const int CarpetPerTree = 320;
    private const double ShedPerSecond = 2.6;
    private const float FallSpeed = 1.15f, FloorInterval = .4f;
    private readonly Flower[] _flowers = new Flower[capacity];
    private readonly bool[] _changed = new bool[capacity];
    private readonly Random _random = random ?? Random.Shared;
    private int _cursor;

    private struct Flower
    {
        internal Vector3 Position;
        internal float Size, Spin, Phase, Floor, FloorAge, Rested;
        internal State State;
    }

    private enum State : byte { Free, Falling, Resting }

    /// <summary>How many flowers the pool holds.</summary>
    internal int Capacity => _flowers.Length;

    /// <summary>Flowers in the air.</summary>
    internal int Falling => Count(State.Falling);

    /// <summary>Flowers on the ground or on water.</summary>
    internal int Resting => Count(State.Resting);

    /// <summary>Flowers one tree lets go per second; stronger wind takes more.</summary>
    internal static double ShedRate((double East, double North) wind) =>
        ShedPerSecond * Math.Min(3, .6 + double.Hypot(wind.East, wind.North) * .25);

    /// <summary>Lets one flower go from the crown of a tree of this height standing at <paramref name="root"/>.</summary>
    internal void Shed(Vector3 root, float height)
    {
        ref var flower = ref Next();
        flower.Position = root + Crown(height);
        flower.State = State.Falling;
        flower.FloorAge = FloorInterval;
        flower.Floor = float.NegativeInfinity;
    }

    /// <summary>Flowers that fell before the tree was seen, so the ground under it starts coloured.</summary>
    internal void Carpet(Vector3 root, float height, int count, double seconds, double strength, Func<double, double, double> floor)
    {
        for (var n = 0; n < count; n++)
        {
            ref var flower = ref Next();
            var offset = Crown(height);
            var air = offset.Y / FallSpeed;
            var rested = _random.NextSingle() * Rest;
            var wind = WorldWind.At(root.X, root.Z, Math.Max(0, seconds - rested), strength);
            var place = root + offset + new Vector3((float)wind.East, 0, (float)wind.North) * (Drift * air);
            flower.Position = place with { Y = (float)floor(place.X, place.Z) };
            flower.State = State.Resting;
            flower.Rested = rested;
        }
    }

    /// <summary>Moves the flowers. <paramref name="floor"/> gives the height of ground or water at x, z.</summary>
    internal void Advance(float delta, double seconds, double strength, Func<double, double, double> floor)
    {
        for (var i = 0; i < _flowers.Length; i++)
        {
            ref var flower = ref _flowers[i];
            if (flower.State == State.Free) continue;
            if (flower.State == State.Resting)
            {
                flower.Rested += delta;
                // A flower lying at full size has nothing new to draw.
                if (flower.Rested < Rest) continue;
                if (flower.Rested >= Rest + Fade) flower.State = State.Free;
                _changed[i] = true;
                continue;
            }
            var wind = WorldWind.At(flower.Position.X, flower.Position.Z, seconds, strength);
            flower.Phase += delta * 2.4f;
            // Open flowers rock from side to side as they come down.
            var (sin, cos) = MathF.SinCos(flower.Phase);
            flower.Position += new Vector3(
                (float)wind.East * Drift + cos * .35f,
                -FallSpeed * (.85f + .3f * sin * sin),
                (float)wind.North * Drift - sin * .35f) * delta;
            flower.Spin += delta * 1.6f;
            flower.FloorAge += delta;
            if (flower.FloorAge >= FloorInterval)
            {
                flower.FloorAge = 0;
                flower.Floor = (float)floor(flower.Position.X, flower.Position.Z);
            }
            if (flower.Position.Y <= flower.Floor)
            {
                flower.Position.Y = (float)floor(flower.Position.X, flower.Position.Z);
                flower.State = State.Resting;
                flower.Rested = 0;
            }
            _changed[i] = true;
        }
    }

    /// <summary>Whether the flower has something new to draw since the last call.</summary>
    internal bool TakeChange(int slot)
    {
        var changed = _changed[slot];
        _changed[slot] = false;
        return changed;
    }

    /// <summary>Whether the flower is in the air or on the ground.</summary>
    internal bool Visible(int slot) => _flowers[slot].State != State.Free;

    /// <summary>Where the flower is.</summary>
    internal Vector3 Position(int slot) => _flowers[slot].Position;

    /// <summary>The turn around the vertical, in radians.</summary>
    internal float Spin(int slot) => _flowers[slot].Spin;

    /// <summary>The lean, in radians. On the ground a flower lies almost flat, each one tilted its own way.</summary>
    internal float Tilt(int slot) => _flowers[slot].State == State.Falling
        ? .7f * MathF.Sin(_flowers[slot].Phase) : .25f * MathF.Sin(_flowers[slot].Phase * 7);

    /// <summary>The scale to draw, shrinking at the end of the rest.</summary>
    internal float Size(int slot) => Math.Max(.001f, _flowers[slot].Size * (_flowers[slot].State == State.Falling
        ? 1 : Math.Clamp((Rest + Fade - _flowers[slot].Rested) / Fade, 0, 1)));

    private int Count(State state)
    {
        var count = 0;
        foreach (ref readonly var flower in _flowers.AsSpan()) if (flower.State == state) count++;
        return count;
    }

    private ref Flower Next()
    {
        var index = _cursor;
        _cursor = (_cursor + 1) % _flowers.Length;
        _changed[index] = true;
        ref var flower = ref _flowers[index];
        flower = new Flower { Size = .8f + _random.NextSingle() * .5f, Spin = _random.NextSingle() * MathF.Tau, Phase = _random.NextSingle() * MathF.Tau };
        return ref flower;
    }

    // A point inside a rounded crown that starts at 45% of the tree's height.
    private Vector3 Crown(float height)
    {
        var spread = _random.NextSingle();
        var (sin, cos) = MathF.SinCos(_random.NextSingle() * MathF.Tau);
        var reach = MathF.Sqrt(spread) * height * .42f;
        var up = height * (.45f + .5f * _random.NextSingle() * MathF.Sqrt(1 - spread));
        return new(cos * reach, up, -sin * reach);
    }
}
