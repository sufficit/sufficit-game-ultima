using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The drops breaking on the plants nearest to the eye while it rains: which plants, when, where on the leaves and how
/// large. It uses no renderer type; places are in the axes of the scattered copies (Z mirrored).
/// </summary>
internal sealed class WorldRainSplashes
{
    internal const int Plants = 4, PerPlant = 4, Capacity = Plants * PerPlant;
    internal const float Threshold = .12f, Reach = 14;
    private const double ScanInterval = .25, Rate = 1.23;
    private readonly List<(WorldScatterSet Set, Vector3[] Contacts, Vector3 Center, float Height)> _plants = [];
    private readonly List<(int Plant, int Copy, float Distance)> _near = [];
    private readonly bool[] _shown = new bool[Capacity];
    private readonly Vector3[] _position = new Vector3[Capacity];
    private readonly float[] _size = new float[Capacity];
    private double _scanned = double.NegativeInfinity;

    /// <summary>How many splashes are in sight.</summary>
    internal int Visible => _shown.Count(shown => shown);

    /// <summary>Lets drops break on the copies of a plant.</summary>
    /// <param name="set">The copies.</param>
    /// <param name="contacts">Points of the model a vertical drop reaches; without any, the plant takes no drops.</param>
    /// <param name="center">Centre of the model.</param>
    /// <param name="height">Height of the model.</param>
    internal void Register(WorldScatterSet set, Vector3[] contacts, Vector3 center, float height)
    {
        if (contacts.Length > 0) _plants.Add((set, contacts, center, height));
    }

    /// <summary>Decides the splashes of this moment; <paramref name="time"/> is in seconds.</summary>
    internal void Advance(double time, float rain, Vector3 eye)
    {
        if (rain <= Threshold)
        {
            Array.Clear(_shown);
            return;
        }
        if (time - _scanned >= ScanInterval || time < _scanned) Scan(time, eye);
        var beat = time * Rate;
        for (var i = 0; i < Capacity; i++)
        {
            var phase = (float)((beat + i * .618034) % 1);
            var slot = i / PerPlant;
            _shown[i] = slot < _near.Count && phase <= .12f + rain * .11f && _plants[_near[slot].Plant].Set.IsShown(_near[slot].Copy);
            if (!_shown[i]) continue;
            var (set, contacts, _, height) = _plants[_near[slot].Plant];
            var copy = _near[slot].Copy;
            _position[i] = Place(set, copy, contacts[(int)((i * 11 + (long)beat) % contacts.Length)]);
            _size[i] = Math.Max(.035f, height * set.Scale(copy).Y * (.014f + phase * .065f));
        }
    }

    /// <summary>Whether this splash is in sight now.</summary>
    internal bool IsShown(int slot) => _shown[slot];

    /// <summary>Where a splash in sight is.</summary>
    internal Vector3 Position(int slot) => _position[slot];

    /// <summary>How large a splash in sight is.</summary>
    internal float Size(int slot) => _size[slot];

    // A point of the model, at the place, turn and size of one copy.
    private static Vector3 Place(WorldScatterSet set, int copy, Vector3 point) =>
        Vector3.Transform(point * set.Scale(copy), set.Rotation(copy)) + set.Translation(copy);

    // The nearest plants, looked up four times a second.
    private void Scan(double time, Vector3 eye)
    {
        _scanned = time;
        _near.Clear();
        for (var p = 0; p < _plants.Count; p++)
        {
            var (set, _, center, _) = _plants[p];
            for (var i = 0; i < set.Count; i++)
            {
                if (!set.IsShown(i)) continue;
                var distance = Vector3.DistanceSquared(eye, Place(set, i, center));
                if (distance >= Reach * Reach) continue;
                var at = _near.Count;
                while (at > 0 && _near[at - 1].Distance > distance) at--;
                if (at == Plants) continue;
                _near.Insert(at, (p, i, distance));
                if (_near.Count > Plants) _near.RemoveAt(Plants);
            }
        }
    }
}
