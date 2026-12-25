using System.Numerics;
using System.Runtime.Versioning;
using System.Text;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>Rooted hair ribbons in the Innerscene bind space, with +Z toward the face and distances in metres.</summary>
[SupportedOSPlatform("browser")]
internal sealed partial class GraphicsCastStrands
{
    internal const int Count = 100_000;
    private const int BatchSize = 10_000;
    private const int Phases = 64;
    private const int FlutterJoint = 4;
    private readonly Material _material;
    private readonly Vector4 _color;
    private readonly float _roughness;
    private readonly Node[] _joints = new Node[FlutterJoint + Phases];
    private readonly (Vector3 Origin, Vector3 U, Vector3 V, Vector3 Normal, double Limit)[] _scalp;
    private readonly GraphicsCastStyle _style;
    private readonly uint _seed;
    private Vector3 _lean;

    private GraphicsCastStrands(GraphicsCastStyle style, uint seed, Vector3 color, Matrix4x4 bindToHead,
        (Vector3, Vector3, Vector3, Vector3, double)[] scalp)
    {
        (_style, _seed, _scalp) = (style, seed, scalp);
        _color = new Vector4(color, 1);
        _roughness = .52f - .30f * style.HairOil + .30f * style.HairDryness;
        _material = new Material { Name = "cast-shaft", MetallicFactor = 0, DoubleSided = true };
        if (style.HairPattern == "coily")
        {
            // Use the actual fibre tangents to shape the lobe and keep dry tips free of sharp pinpoints.
            _roughness = .62f - .27f * style.HairOil + .25f * style.HairDryness;
            _material.SpecularFactor = .55f + .30f * style.HairOil;
            _material.AnisotropyStrength = .71f;
            // A small coloured transmission term gives backlit coils a rim without lighting the whole surface.
            _material.DiffuseTransmissionFactor = .09f;
            _material.DiffuseTransmissionColorFactor = color;
        }
        Node = new Node("cast-hair-strands") { LocalMatrix = bindToHead, Mesh = new Mesh(), Skin = new Skin() };
        for (var i = 0; i < _joints.Length; i++)
        {
            _joints[i] = Node.AddChild(new Node());
            Node.Skin.Joints.Add(_joints[i]);
        }
        // Graphics derives skinned bounds from joint locations. Cover the groom and its weather offsets.
        for (var corner = 0; corner < 8; corner++)
            Node.Skin.Joints.Add(Node.AddChild(new Node { Translation = new(
                (corner & 1) == 0 ? -.23f : .23f, (corner & 2) == 0 ? 1.34f : 1.84f, (corner & 4) == 0 ? -.16f : .27f) }));
    }

    internal Node Node { get; }
    internal int Built { get; private set; }
    internal float Motion { get; private set; }

    internal static GraphicsCastStrands? Create(MeshPrimitive scalp, GraphicsCastStyle style, string id,
        Vector3 color, Matrix4x4 bindToHead)
    {
        var faces = Scalp(scalp, style.HairPattern == "coily");
        if (faces.Length == 0) return null;
        var seed = 2166136261u;
        foreach (var character in id.EnumerateRunes()) seed = unchecked((seed ^ (uint)character.Value) * 16777619u);
        return new GraphicsCastStrands(style, seed, color, bindToHead, faces);
    }

    // Process one batch per frame so moving next to the avatar does not build the whole groom in one tick.
    internal void Grow()
    {
        if (Built == Count) return;
        Node.Mesh!.Primitives.Add(Ribbons(Built, BatchSize, _style, _seed));
        Built += BatchSize;
    }

    internal void Animate(double time, double delta, Vector3 worldWind, float wet)
    {
        if (!Matrix4x4.Invert(Node.WorldMatrix, out var toBind)) return;
        var wind = Vector3.Clamp(Vector3.TransformNormal(worldWind, toBind), new(-1), new(1));
        _lean = Vector3.Lerp(_lean, wind, (float)(1 - Math.Exp(-delta * (8 - wet * 3))));
        var gust = Math.Min(1, new Vector2(_lean.X, _lean.Z).Length());
        var bend = .027f * (1 - .5f * wet);
        _joints[1].Translation = 4.05f * new Vector3(_lean.X * bend, -.013f * wet, _lean.Z * bend);
        _joints[2].Translation = new(-.018f * wet, 0, 0);
        _joints[3].Translation = -_joints[2].Translation;
        for (var phase = 0; phase < Phases; phase++)
        {
            var flutter = MathF.Sin((float)(time * 6.5 % Math.Tau) + MathF.Tau * phase / Phases) *
                (.0011f + .004f * gust) * (1 - .78f * wet);
            _joints[FlutterJoint + phase].Translation = 3 * flutter * new Vector3(1, 0, .34f);
        }
        Motion = _joints[1].Translation.Length() / 4.05f;
        var shown = GraphicsCastSkin.MaterialWetness(wet);
        var brightness = 1 - .22f * shown;
        _material.BaseColorFactor = _color * new Vector4(brightness, brightness, brightness, 1);
        _material.RoughnessFactor = Math.Clamp(_roughness - .23f * shown, .12f, .96f);
    }

    private static (Vector3, Vector3, Vector3, Vector3, double)[] Scalp(MeshPrimitive skin, bool coily)
    {
        var indices = skin.GetTriangleIndices();
        var positions = skin.Positions;
        var faces = new List<(Vector3, Vector3, Vector3, Vector3, double)>();
        double total = 0;
        for (var i = 0; i + 2 < indices.Length; i += 3)
        {
            var a = positions[indices[i]];
            var b = positions[indices[i + 1]];
            var c = positions[indices[i + 2]];
            if (!InScalp(a) || !InScalp(b) || !InScalp(c)) continue;
            var center = (a + b + c) / 3;
            var (angle, latitude) = Coordinates(center);
            var density = coily ? GraphicsCastCoilyScalp.Density(GraphicsCastCoilyScalp.Setback(angle, latitude))
                : latitude <= Hairline(angle) - .035f ? 1 : 0;
            if (density == 0) continue;
            var u = b - a;
            var v = c - a;
            var cross = Vector3.Cross(u, v);
            var area = cross.Length() * .5f;
            if (area < 1e-9f) continue;
            var normal = cross / (2 * area);
            if (Vector3.Dot(normal, center - ScalpCenter) < 0) normal = -normal;
            total += area * density;
            faces.Add((a, u, v, normal, total));
        }
        return faces.ToArray();

        static bool InScalp(Vector3 p) => p.Y >= 1.53f && Math.Abs(p.X) <= .074f;
    }

    private (Vector3 Root, Vector3 Normal) Follicle(int strand)
    {
        var rank = strand + .5;
        var area = Fraction(rank * .61803398875) * _scalp[^1].Limit;
        var low = 0;
        var high = _scalp.Length - 1;
        while (low < high)
        {
            var mid = (low + high) / 2;
            if (area < _scalp[mid].Limit) high = mid;
            else low = mid + 1;
        }
        var (origin, u, v, normal, _) = _scalp[low];
        var radial = MathF.Sqrt((float)Fraction(rank * .569840291));
        var along = (float)Fraction(rank * .414213562);
        return (origin + u * (radial * (1 - along)) + v * (radial * along), normal);
    }

    private static readonly Vector3 ScalpCenter = new(0, 1.598f, .052f);

    private static (float Angle, float Latitude) Coordinates(Vector3 point)
    {
        var u = point.X / .081f;
        var v = (point.Z - ScalpCenter.Z) / .103f;
        return (MathF.Atan2(u, v), MathF.Atan2(MathF.Sqrt(u * u + v * v), (point.Y - ScalpCenter.Y) / .093f));
    }

    private static float Hairline(float angle) => 1.89f - .85f * Cube(Math.Max(0, MathF.Cos(angle)));
    private static float Cube(float t) => t * t * t;
    private static float Fourth(float t) => t * t * t * t;
    private static double Fraction(double value) => value - Math.Floor(value);

    private static float Random(uint key)
    {
        key = unchecked((key ^ (key >> 16)) * 0x7feb352du);
        key = unchecked((key ^ (key >> 15)) * 0x846ca68bu);
        return (float)((key ^ (key >> 16)) / 4294967296d);
    }

    private static float Diameter(uint seed, int strand, float typical, float fringe)
    {
        var key = seed ^ unchecked((uint)(strand + 1) * 0x9e3779b1u);
        var sample = Random(key) + Random(key ^ 0x85ebca6bu) - 1;
        var center = typical * (1 - .06f * fringe);
        var spread = Math.Min(.26f * typical, sample < 0 ? center - 25 : 125 - center);
        return (center + sample * spread) * 1e-6f;
    }
}
