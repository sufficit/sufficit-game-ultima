using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Boot prints on exposed dirt: a fixed pool of small translucent quads, reused oldest first. The engine decides where
/// a shoe prints (WorldFootsteps) and how fast the print fades (TerrainDirtTracks).
/// </summary>
internal sealed class GraphicsFootprints(Scene scene)
{
    internal const int Capacity = 48;
    private const double FadeStep = .07;
    private readonly Node[] _nodes = new Node[Capacity];
    private readonly Material[] _materials = new Material[Capacity];
    private readonly double[] _opacity = new double[Capacity], _fade = new double[Capacity];
    private double _moisture, _elapsed;
    private int _cursor;

    internal int Visible => _fade.Count(fade => fade > 0);

    /// <summary>Lowest point (engine coordinates) and heading of a shoe ellipsoid with these half sizes: [x, y, z, east, north].</summary>
    internal static double[] Sole(Matrix4x4 world, Vector3 half)
    {
        var x = new Vector3(world.M11, world.M12, world.M13) * half.X;
        var y = new Vector3(world.M21, world.M22, world.M23) * half.Y;
        var z = new Vector3(world.M31, world.M32, world.M33) * half.Z;
        var down = MathF.Max(1e-6f, MathF.Sqrt(x.Y * x.Y + y.Y * y.Y + z.Y * z.Y));
        var point = world.Translation - (x * x.Y + y * y.Y + z * z.Y) / down;
        double heading = Math.Max(1e-6, double.Hypot(z.X, z.Z));
        // The shoe points to the engine's +Z, which is -Z here.
        return [point.X, point.Y, -point.Z, -z.X / heading, z.Z / heading];
    }

    /// <summary>Places one print from the engine's answer: opacity, then four corners as x, y, z.</summary>
    internal void Stamp(ReadOnlySpan<double> print)
    {
        if (_nodes[0] is null) Build();
        var slot = _cursor++ % Capacity;
        var corners = new Vector3[4];
        for (var i = 0; i < 4; i++) corners[i] = new((float)print[1 + i * 3], (float)print[2 + i * 3], -(float)print[3 + i * 3]);
        var forward = (corners[0] + corners[1] - corners[2] - corners[3]) / 2;
        var right = (corners[1] + corners[2] - corners[0] - corners[3]) / 2;
        var ahead = Vector3.Normalize(forward);
        var across = Vector3.Normalize(right - ahead * Vector3.Dot(right, ahead));
        var up = Vector3.Cross(across, ahead);
        var node = _nodes[slot];
        node.Translation = (corners[0] + corners[1] + corners[2] + corners[3]) / 4;
        node.Rotation = Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            across.X, across.Y, across.Z, 0, up.X, up.Y, up.Z, 0, -ahead.X, -ahead.Y, -ahead.Z, 0, 0, 0, 0, 1));
        node.Scale = new(right.Length(), 1, forward.Length());
        (_opacity[slot], _fade[slot]) = (print[0], 1);
        Show(slot);
    }

    internal void Advance(double delta, double rain)
    {
        _elapsed += delta;
        if (_elapsed < FadeStep) return;
        (_moisture, var fadePerSecond) = TerrainDirtTracks.AdvanceWeather(_moisture, rain, _elapsed);
        for (var i = 0; i < Capacity; i++)
        {
            if (_fade[i] <= 0) continue;
            _fade[i] = Math.Max(0, _fade[i] - _elapsed * fadePerSecond);
            Show(i);
        }
        _elapsed = 0;
    }

    /// <summary>Hides the prints at once, or lets new ones appear again.</summary>
    internal void Show(bool visible)
    {
        if (visible || _nodes[0] is null) return;
        for (var i = 0; i < Capacity; i++) (_fade[i], _nodes[i].Visible) = (0, false);
    }

    private void Show(int slot)
    {
        _nodes[slot].Visible = _fade[slot] > 0;
        _materials[slot].BaseColorFactor = new(1, 1, 1, (float)(_opacity[slot] * Math.Sqrt(_fade[slot])));
    }

    // Built at the first print, all at once, so later prints only move and show nodes.
    private void Build()
    {
        const int width = TerrainTrackMasks.Width * TerrainTrackMasks.Variants;
        var texture = new Texture
        {
            Name = "boot-prints",
            Image = Image.FromPixels(width, TerrainTrackMasks.Height, TerrainTrackMasks.Rasterize(), name: "boot-prints"),
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        for (var i = 0; i < Capacity; i++)
        {
            _materials[i] = new Material
            {
                Name = "boot-print", BaseColorTexture = new TextureReference { Texture = texture }, BaseColorFactor = new(1, 1, 1, 0),
                MetallicFactor = 0, RoughnessFactor = 1, AlphaMode = AlphaMode.Blend,
            };
            var left = i % TerrainTrackMasks.Variants / (float)TerrainTrackMasks.Variants;
            var right = left + 1f / TerrainTrackMasks.Variants;
            // A unit quad on the ground, toes to -Z, counter-clockwise from above.
            var primitive = new MeshPrimitive
            {
                Positions = [new(-.5f, 0, -.5f), new(.5f, 0, -.5f), new(.5f, 0, .5f), new(-.5f, 0, .5f)],
                Normals = [Vector3.UnitY, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY],
                Indices = [0, 3, 2, 0, 2, 1], Material = _materials[i],
            };
            primitive.TexCoords.Add([new(left, 0), new(right, 0), new(right, 1), new(left, 1)]);
            var mesh = new Mesh { Name = "boot-print" };
            mesh.Primitives.Add(primitive);
            _nodes[i] = scene.Add(new Node("boot-print-" + i) { Mesh = mesh, Visible = false });
        }
    }
}
