using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Flowers shed by one kind of tree: a fixed pool of instanced copies, reused oldest first. A flower drifts partly with
/// the world wind while it falls, rests where it lands for a while and then shrinks away. Positions are the renderer's,
/// whose Z is the engine's mirrored.
/// </summary>
internal sealed class GraphicsFallingFlowers
{
    // Seconds on the ground at full size, then shrinking. Drift is the share of the wind a flower follows.
    internal const float Rest = 90, Fade = 8, Drift = .45f;
    private const float FallSpeed = 1.15f, Radius = .085f, FloorInterval = .4f;
    private readonly NodeInstances _copies;
    private readonly Flower[] _flowers;
    private readonly Random _random;
    private int _cursor;

    private struct Flower
    {
        internal Vector3 Position;
        internal float Size, Spin, Phase, Floor, FloorAge, Rested;
        internal State State;
    }

    private enum State : byte { Free, Falling, Resting }

    internal GraphicsFallingFlowers(Scene scene, string name, Vector3 color, int capacity, Random? random = null)
    {
        _random = random ?? Random.Shared;
        _flowers = new Flower[capacity];
        _copies = new(capacity) { DrawDistance = 60, FadeDistance = 10, ShadowDistance = 12 };
        for (var i = 0; i < capacity; i++) _copies.SetVisible(i, false);
        scene.Add(new Node(name) { Mesh = Blossom(name, color), Instances = _copies });
    }

    /// <summary>Flowers in the air.</summary>
    internal int Falling => _flowers.Count(flower => flower.State == State.Falling);

    /// <summary>Flowers on the ground or on water.</summary>
    internal int Resting => _flowers.Count(flower => flower.State == State.Resting);

    /// <summary>Mean position of the flowers on the ground, for the checks.</summary>
    internal Vector3 RestingCenter => _flowers.Where(flower => flower.State == State.Resting)
        .Aggregate(Vector3.Zero, (sum, flower) => sum + flower.Position) / Math.Max(1, Resting);

    /// <summary>Lets one flower go from the crown of a tree of this height standing at <paramref name="root"/>.</summary>
    internal void Shed(Vector3 root, float height)
    {
        ref var flower = ref Next(out var index);
        flower.Position = root + Crown(height);
        flower.State = State.Falling;
        flower.FloorAge = FloorInterval;
        flower.Floor = float.NegativeInfinity;
        Show(index);
    }

    /// <summary>Flowers that fell before the tree was seen, so the ground under it starts coloured.</summary>
    internal void Carpet(Vector3 root, float height, int count, double seconds, double strength, Func<double, double, double> floor)
    {
        for (var n = 0; n < count; n++)
        {
            ref var flower = ref Next(out var index);
            var offset = Crown(height);
            var air = offset.Y / FallSpeed;
            var rested = _random.NextSingle() * Rest;
            var wind = WorldWind.At(root.X, -root.Z, Math.Max(0, seconds - rested), strength);
            var place = root + offset + new Vector3((float)wind.East, 0, (float)-wind.North) * (Drift * air);
            flower.Position = place with { Y = (float)floor(place.X, -place.Z) };
            flower.State = State.Resting;
            flower.Rested = rested;
            Show(index);
        }
    }

    /// <summary>Moves the flowers. <paramref name="floor"/> gives the height of ground or water at an engine position.</summary>
    internal void Advance(float delta, double seconds, double strength, Func<double, double, double> floor)
    {
        for (var i = 0; i < _flowers.Length; i++)
        {
            ref var flower = ref _flowers[i];
            if (flower.State == State.Free) continue;
            if (flower.State == State.Resting)
            {
                flower.Rested += delta;
                if (flower.Rested < Rest) continue;
                if (flower.Rested >= Rest + Fade)
                {
                    flower.State = State.Free;
                    _copies.SetVisible(i, false);
                    continue;
                }
                Show(i);
                continue;
            }
            var wind = WorldWind.At(flower.Position.X, -flower.Position.Z, seconds, strength);
            flower.Phase += delta * 2.4f;
            // Open flowers rock from side to side as they come down.
            var (sin, cos) = MathF.SinCos(flower.Phase);
            flower.Position += new Vector3(
                (float)wind.East * Drift + cos * .35f,
                -FallSpeed * (.85f + .3f * sin * sin),
                (float)-wind.North * Drift + sin * .35f) * delta;
            flower.Spin += delta * 1.6f;
            flower.FloorAge += delta;
            if (flower.FloorAge >= FloorInterval)
            {
                flower.FloorAge = 0;
                flower.Floor = (float)floor(flower.Position.X, -flower.Position.Z);
            }
            if (flower.Position.Y <= flower.Floor)
            {
                flower.Position.Y = (float)floor(flower.Position.X, -flower.Position.Z);
                flower.State = State.Resting;
                flower.Rested = 0;
            }
            Show(i);
        }
    }

    private ref Flower Next(out int index)
    {
        index = _cursor;
        _cursor = (_cursor + 1) % _flowers.Length;
        ref var flower = ref _flowers[index];
        flower = new Flower { Size = .8f + _random.NextSingle() * .5f, Spin = _random.NextSingle() * MathF.Tau, Phase = _random.NextSingle() * MathF.Tau };
        _copies.SetVisible(index, true);
        return ref flower;
    }

    // A point inside a rounded crown that starts at 45% of the tree's height.
    private Vector3 Crown(float height)
    {
        var out2 = _random.NextSingle();
        var (sin, cos) = MathF.SinCos(_random.NextSingle() * MathF.Tau);
        var reach = MathF.Sqrt(out2) * height * .42f;
        var up = height * (.45f + .5f * _random.NextSingle() * MathF.Sqrt(1 - out2));
        return new(cos * reach, up, sin * reach);
    }

    private void Show(int index)
    {
        ref var flower = ref _flowers[index];
        var falling = flower.State == State.Falling;
        // On the ground a flower lies almost flat, each one tilted its own way.
        var tilt = falling ? .7f * MathF.Sin(flower.Phase) : .25f * MathF.Sin(flower.Phase * 7);
        var size = flower.Size * (falling ? 1 : Math.Clamp((Rest + Fade - flower.Rested) / Fade, 0, 1));
        var rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, flower.Spin) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, tilt);
        _copies.Set(index, flower.Position + new Vector3(0, .02f, 0), rotation, new(Math.Max(size, .001f)));
    }

    // Five petals around a slightly deeper centre, lit from above from both sides.
    private static Mesh Blossom(string name, Vector3 color)
    {
        const int rim = 10;
        var positions = new Vector3[rim + 1];
        var normals = new Vector3[rim + 1];
        var colors = new Vector4[rim + 1];
        var indices = new uint[rim * 3];
        Array.Fill(normals, Vector3.UnitY);
        colors[0] = new(.72f, .5f, .45f, 1);
        for (var i = 0; i < rim; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / rim);
            var tip = i % 2 == 0;
            var reach = Radius * (tip ? 1 : .55f);
            positions[i + 1] = new(cos * reach, Radius * (tip ? .3f : .16f), sin * reach);
            colors[i + 1] = tip ? Vector4.One : new(.88f, .85f, .85f, 1);
            // Counter-clockwise seen from above.
            (indices[i * 3], indices[i * 3 + 1], indices[i * 3 + 2]) = (0, (uint)((i + 1) % rim + 1), (uint)(i + 1));
        }
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(new MeshPrimitive
        {
            Positions = positions, Normals = normals, Colors = colors, Indices = indices,
            Material = new Material { Name = name, BaseColorFactor = new(color, 1), MetallicFactor = 0, RoughnessFactor = .8f, DoubleSided = true },
        });
        return mesh;
    }
}
