using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Dust kicked up by shoes on dry dirt: a fixed pool of soft quads that face the camera, reused oldest first. The engine
/// decides where dust rises and how the wind carries it (WorldFootsteps). As with the boot prints, a puff fades by
/// showing another node with a fixed, fainter material, so playing never edits a mesh or a material.
/// </summary>
internal sealed class GraphicsStepDust
{
    internal const int Capacity = 36, Levels = 5;
    private const float Gravity = .10f;
    private const int TextureSize = 32;
    private readonly Node[] _nodes = new Node[Capacity * Levels];
    private readonly int[] _shown = new int[Capacity];
    private readonly Vector3[] _position = new Vector3[Capacity], _velocity = new Vector3[Capacity];
    private readonly float[] _age = new float[Capacity], _life = new float[Capacity], _alpha = new float[Capacity];
    private readonly float[] _startSize = new float[Capacity], _endSize = new float[Capacity];
    private readonly Material[] _materials = new Material[Levels];
    private readonly Random _random;
    private float _faintest, _strongest, _shortestLife, _longestLife;
    private int _cursor;

    // Built with the scene, so the first puff does not rebuild anything during play.
    internal GraphicsStepDust(Scene scene, Random? random = null)
    {
        _random = random ?? Random.Shared;
        Array.Fill(_shown, -1);
        Configure(WorldFootsteps.DefaultIntensity, WorldFootsteps.DefaultVariation);
        Build(scene);
    }

    /// <summary>
    /// Sets how opaque and how varied the next puffs are, as the Babylon.js game does. Only this call, which follows a
    /// player's choice, edits the shared materials; playing never does.
    /// </summary>
    internal void Configure(double intensity, double variation)
    {
        var alpha = .36f * (float)intensity;
        var varied = (float)variation;
        (_shortestLife, _longestLife) = (.70f - .27f * varied, .70f + .42f * varied);
        // Without dust nothing new rises; the puffs in the air keep their shades until they fade.
        if (alpha <= 0) return;
        _faintest = alpha * (1 - .40f * varied);
        var strongest = alpha * (1 + .40f * varied);
        if (strongest == _strongest) return;
        _strongest = strongest;
        for (var level = 0; level < Levels; level++)
            if (_materials[level] is { } material) material.BaseColorFactor = Shade(level);
    }

    private Vector4 Shade(int level) => new(.68f, .565f, .42f, _strongest * (level + 1) / Levels);

    internal int Visible => _life.Count(life => life > 0);

    /// <summary>Starts the engine's particles: x, y, z and the velocity dx, dy, dz of each, in engine coordinates.</summary>
    internal void Kick(ReadOnlySpan<double> particles)
    {
        for (var i = 0; i + 5 < particles.Length; i += 6)
        {
            var slot = _cursor++ % Capacity;
            _position[slot] = new((float)particles[i], (float)particles[i + 1], -(float)particles[i + 2]);
            _velocity[slot] = new((float)particles[i + 3], (float)particles[i + 4], -(float)particles[i + 5]);
            _age[slot] = 0;
            _life[slot] = Between(_shortestLife, _longestLife);
            _alpha[slot] = Between(_faintest, _strongest);
            _startSize[slot] = Between(.15f, .22f);
            _endSize[slot] = Between(.30f, .48f);
        }
    }

    /// <summary>Moves, grows and fades the puffs; <paramref name="alpha"/> and <paramref name="beta"/> are the orbit camera's angles.</summary>
    internal void Advance(double delta, float alpha, float beta)
    {
        var step = (float)delta;
        var facing = Facing(alpha, beta);
        for (var i = 0; i < Capacity; i++)
        {
            if (_life[i] <= 0) continue;
            _age[i] += step;
            if (_age[i] >= _life[i])
            {
                _life[i] = 0;
                Show(i, -1);
                continue;
            }
            _velocity[i].Y -= Gravity * step;
            _position[i] += _velocity[i] * step;
            var progress = _age[i] / _life[i];
            var level = Level(_alpha[i] * (1 - progress));
            var node = _nodes[i * Levels + level];
            (node.Translation, node.Rotation, node.Scale) =
                (_position[i], facing, new Vector3(float.Lerp(_startSize[i], _endSize[i], progress)));
            Show(i, level);
        }
    }

    /// <summary>Hides every puff at once.</summary>
    internal void Clear()
    {
        for (var i = 0; i < Capacity; i++)
        {
            _life[i] = 0;
            Show(i, -1);
        }
    }

    private float Between(float low, float high) => float.Lerp(low, high, _random.NextSingle());

    private int Level(float alpha) => Math.Clamp((int)MathF.Ceiling(alpha / _strongest * Levels) - 1, 0, Levels - 1);

    private void Show(int slot, int level)
    {
        if (level == _shown[slot]) return;
        if (_shown[slot] >= 0) _nodes[slot * Levels + _shown[slot]].Visible = false;
        if (level >= 0) _nodes[slot * Levels + level].Visible = true;
        _shown[slot] = level;
    }

    // The quad's +Z looks at the camera. The right axis comes from alpha alone, so looking straight down stays defined.
    private static Quaternion Facing(float alpha, float beta)
    {
        var back = new Vector3(MathF.Sin(beta) * MathF.Cos(alpha), MathF.Cos(beta), MathF.Sin(beta) * MathF.Sin(alpha));
        var right = new Vector3(MathF.Sin(alpha), 0, -MathF.Cos(alpha));
        var up = Vector3.Cross(back, right);
        return Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, back.X, back.Y, back.Z, 0, 0, 0, 0, 1));
    }

    private void Build(Scene scene)
    {
        var texture = new Texture
        {
            Name = "step-dust",
            Image = Image.FromPixels(TextureSize, TextureSize, Puff(), name: "step-dust"),
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        for (var level = 0; level < Levels; level++)
        {
            var material = new Material
            {
                Name = "step-dust", BaseColorTexture = new TextureReference { Texture = texture },
                BaseColorFactor = Shade(level),
                MetallicFactor = 0, RoughnessFactor = 1, AlphaMode = AlphaMode.Blend,
            };
            _materials[level] = material;
            var mesh = Quad(material);
            for (var i = 0; i < Capacity; i++)
                _nodes[i * Levels + level] = scene.Add(new Node($"step-dust-{i}-{level}") { Mesh = mesh, Visible = false });
        }
    }

    // Three soft overlapping discs, as the Babylon.js sprite painted them.
    private static byte[] Puff()
    {
        var pixels = new byte[TextureSize * TextureSize * 4];
        for (var y = 0; y < TextureSize; y++)
            for (var x = 0; x < TextureSize; x++)
            {
                var clear = 1f;
                foreach (var (cx, cy, radius) in (ReadOnlySpan<(float, float, float)>)[(15, 16, 14), (11, 12, 9), (21, 18, 9)])
                {
                    var t = MathF.Min(1, Vector2.Distance(new(x + .5f, y + .5f), new(cx, cy)) / radius);
                    clear *= 1 - (t < .55f ? float.Lerp(.5f, .18f, t / .55f) : float.Lerp(.18f, 0, (t - .55f) / .45f));
                }
                var at = (y * TextureSize + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = 255;
                pixels[at + 3] = (byte)MathF.Round((1 - clear) * 255);
            }
        return pixels;
    }

    // Lit from above like the ground, whatever way the quad turns.
    private static Mesh Quad(Material material)
    {
        var primitive = new MeshPrimitive
        {
            Positions = [new(-.5f, -.5f, 0), new(.5f, -.5f, 0), new(.5f, .5f, 0), new(-.5f, .5f, 0)],
            Normals = [Vector3.UnitY, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY],
            Indices = [0, 1, 2, 0, 2, 3], Material = material,
        };
        primitive.TexCoords.Add([new(0, 1), new(1, 1), new(1, 0), new(0, 0)]);
        var mesh = new Mesh { Name = "step-dust" };
        mesh.Primitives.Add(primitive);
        return mesh;
    }
}
