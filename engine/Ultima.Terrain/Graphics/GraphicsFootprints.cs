using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Boot prints on exposed dirt: a fixed pool of small translucent quads, reused oldest first. The engine decides where
/// a shoe prints (WorldFootsteps) and how fast the print fades (TerrainDirtTracks).
/// Editing a material or a mesh makes the renderer rebuild its part table and redraw every shadow map, so a print fades
/// by showing another node with a fixed, fainter material: after construction only transforms and visibility change.
/// </summary>
internal sealed class GraphicsFootprints
{
    internal const int Capacity = 48, Levels = 8;
    private const double FadeStep = .07;
    // One node per print and opacity level; at most one of a print's nodes is visible.
    private readonly Node[] _nodes = new Node[Capacity * Levels];
    private readonly int[] _shown = new int[Capacity];
    private readonly double[] _opacity = new double[Capacity], _fade = new double[Capacity];
    private double _moisture, _elapsed;
    private int _cursor;

    // Built with the scene, so the first print does not rebuild anything during play.
    internal GraphicsFootprints(Scene scene)
    {
        Array.Fill(_shown, -1);
        Build(scene);
    }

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
        var slot = _cursor++ % Capacity;
        var corners = new Vector3[4];
        for (var i = 0; i < 4; i++) corners[i] = new((float)print[1 + i * 3], (float)print[2 + i * 3], -(float)print[3 + i * 3]);
        var forward = (corners[0] + corners[1] - corners[2] - corners[3]) / 2;
        var right = (corners[1] + corners[2] - corners[0] - corners[3]) / 2;
        var ahead = Vector3.Normalize(forward);
        var across = Vector3.Normalize(right - ahead * Vector3.Dot(right, ahead));
        var up = Vector3.Cross(across, ahead);
        var translation = (corners[0] + corners[1] + corners[2] + corners[3]) / 4;
        var rotation = Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            across.X, across.Y, across.Z, 0, up.X, up.Y, up.Z, 0, -ahead.X, -ahead.Y, -ahead.Z, 0, 0, 0, 0, 1));
        var scale = new Vector3(right.Length(), 1, forward.Length());
        for (var level = 0; level < Levels; level++)
        {
            var node = _nodes[slot * Levels + level];
            (node.Translation, node.Rotation, node.Scale) = (translation, rotation, scale);
        }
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
        if (visible) return;
        for (var i = 0; i < Capacity; i++)
        {
            _fade[i] = 0;
            Show(i);
        }
    }

    private void Show(int slot)
    {
        var level = _fade[slot] > 0 ? Level(_opacity[slot] * Math.Sqrt(_fade[slot])) : -1;
        if (level == _shown[slot]) return;
        if (_shown[slot] >= 0) _nodes[slot * Levels + _shown[slot]].Visible = false;
        if (level >= 0) _nodes[slot * Levels + level].Visible = true;
        _shown[slot] = level;
    }

    private static int Level(double opacity) => Math.Clamp((int)Math.Round(opacity * Levels) - 1, 0, Levels - 1);

    private void Build(Scene scene)
    {
        const int width = TerrainTrackMasks.Width * TerrainTrackMasks.Variants;
        var texture = new Texture
        {
            Name = "boot-prints",
            Image = Image.FromPixels(width, TerrainTrackMasks.Height, TerrainTrackMasks.Rasterize(), name: "boot-prints"),
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        for (var level = 0; level < Levels; level++)
        {
            var material = new Material
            {
                Name = "boot-print", BaseColorTexture = new TextureReference { Texture = texture },
                BaseColorFactor = new(1, 1, 1, (level + 1f) / Levels),
                MetallicFactor = 0, RoughnessFactor = 1, AlphaMode = AlphaMode.Blend,
            };
            var meshes = new Mesh[TerrainTrackMasks.Variants];
            for (var variant = 0; variant < meshes.Length; variant++) meshes[variant] = Quad(material, variant);
            for (var i = 0; i < Capacity; i++)
                _nodes[i * Levels + level] = scene.Add(new Node($"boot-print-{i}-{level}") { Mesh = meshes[i % meshes.Length], Visible = false });
        }
    }

    // A unit quad on the ground, toes to -Z, counter-clockwise from above.
    private static Mesh Quad(Material material, int variant)
    {
        var left = variant / (float)TerrainTrackMasks.Variants;
        var right = left + 1f / TerrainTrackMasks.Variants;
        var primitive = new MeshPrimitive
        {
            Positions = [new(-.5f, 0, -.5f), new(.5f, 0, -.5f), new(.5f, 0, .5f), new(-.5f, 0, .5f)],
            Normals = [Vector3.UnitY, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY],
            Indices = [0, 3, 2, 0, 2, 1], Material = material,
        };
        primitive.TexCoords.Add([new(left, 0), new(right, 0), new(right, 1), new(left, 1)]);
        var mesh = new Mesh { Name = "boot-print" };
        mesh.Primitives.Add(primitive);
        return mesh;
    }
}
