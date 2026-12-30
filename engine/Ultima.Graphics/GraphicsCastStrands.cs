using System.Numerics;
using System.Runtime.Versioning;
using System.Text;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>Rooted hair ribbons in the Innerscene bind space, with +Z toward the face and distances in metres.</summary>
[SupportedOSPlatform("browser")]
internal sealed class GraphicsCastStrands
{
    internal const int Count = 100_000;
    private const int BatchSize = 10_000;
    private const int Phases = 64;
    private const int FlutterJoint = 4;
    private readonly Material _material;
    private readonly Vector4 _color;
    private readonly float _roughness;
    private readonly Node[] _joints = new Node[FlutterJoint + Phases];
    private readonly WorldHairRoots _roots;
    private readonly WorldCastStyle _style;
    private readonly uint _seed;
    private readonly WorldHairSway _sway = new();

    private GraphicsCastStrands(WorldCastStyle style, uint seed, Vector3 color, Matrix4x4 bindToHead,
        WorldHairRoots roots)
    {
        (_style, _seed, _roots) = (style, seed, roots);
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

    internal static GraphicsCastStrands? Create(MeshPrimitive scalp, WorldCastStyle style, string id,
        Vector3 color, Matrix4x4 bindToHead)
    {
        if (WorldHairRoots.Find(scalp.Positions, scalp.GetTriangleIndices(), style.HairPattern == "coily") is not { } roots)
            return null;
        var seed = 2166136261u;
        foreach (var character in id.EnumerateRunes()) seed = unchecked((seed ^ (uint)character.Value) * 16777619u);
        return new GraphicsCastStrands(style, seed, color, bindToHead, roots);
    }

    // Process one batch per frame so moving next to the avatar does not build the whole groom in one tick.
    internal void Grow()
    {
        if (Built == Count) return;
        Node.Mesh!.Primitives.Add(Ribbons(Built, BatchSize));
        Built += BatchSize;
    }

    internal void Animate(double time, double delta, Vector3 worldWind, float wet)
    {
        if (!Matrix4x4.Invert(Node.WorldMatrix, out var toBind)) return;
        _sway.Advance(time, delta, Vector3.TransformNormal(worldWind, toBind), wet);
        _joints[1].Translation = 4.05f * _sway.Bend;
        _joints[2].Translation = new(-_sway.Clump, 0, 0);
        _joints[3].Translation = -_joints[2].Translation;
        for (var phase = 0; phase < Phases; phase++)
            _joints[FlutterJoint + phase].Translation = 3 * _sway.Flutter(phase, Phases);
        Motion = _sway.Bend.Length();
        var shown = GraphicsCastSkin.MaterialWetness(wet);
        var brightness = 1 - .22f * shown;
        _material.BaseColorFactor = _color * new Vector4(brightness, brightness, brightness, 1);
        _material.RoughnessFactor = Math.Clamp(_roughness - .23f * shown, .12f, .96f);
    }

    private MeshPrimitive Ribbons(int first, int count)
    {
        var hair = WorldHairRibbons.Build(_roots, _style, _seed, first, count, Phases);
        var joints = new JointIndices[hair.Positions.Length];
        var vertices = joints.Length / count;
        for (var strand = 0; strand < count; strand++)
        {
            var (left, phase) = hair.Strands[strand];
            Array.Fill(joints, new JointIndices(0, 1, left ? (ushort)3 : (ushort)2, (ushort)(FlutterJoint + phase)),
                strand * vertices, vertices);
        }
        return new MeshPrimitive { Positions = hair.Positions, Normals = hair.Normals, Tangents = hair.Tangents,
            Colors = hair.Colors, Indices = hair.Indices, Joints = joints, Weights = hair.Weights, Material = _material };
    }
}
