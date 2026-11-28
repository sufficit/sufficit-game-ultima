using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>
/// Gerador procedural de GLB low-poly determinístico por prompt+seed (arquétipos: cristal,
/// totem e flor encantada — cores derivadas do hash). Escreve o binário glTF 2.0 na mão:
/// um mesh não indexado com flat normals e um material de cor sólida.
/// </summary>
static class GlbProcedural
{
    public const double ScaleM = 0.9;

    public static byte[] Build(string prompt, int seed)
    {
        var rng = new Rng((uint)seed);
        var hue = (float)((seed >>> 8) % 360) / 360f;
        var archetype = (seed >>> 3) % 3;

        var pos = new List<float>();
        var nrm = new List<float>();

        if (archetype == 0) BuildCrystal(pos, nrm, rng, hue);
        else if (archetype == 1) BuildTotem(pos, nrm, rng, hue);
        else BuildFlower(pos, nrm, rng, hue);

        var (r, g, b) = Hsl(hue, 0.55f, 0.55f);
        return Glb(pos.ToArray(), nrm.ToArray(), r, g, b);
    }

    static void Tri(List<float> pos, List<float> nrm, float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz)
    {
        var ux = bx - ax; var uy = by - ay; var uz = bz - az;
        var vx = cx - ax; var vy = cy - ay; var vz = cz - az;
        var nx = uy * vz - uz * vy; var ny = uz * vx - ux * vz; var nz = ux * vy - uy * vx;
        var len = MathF.Max(1e-6f, MathF.Sqrt(nx * nx + ny * ny + nz * nz));
        nx /= len; ny /= len; nz /= len;
        pos.Add(ax); pos.Add(ay); pos.Add(az); nrm.Add(nx); nrm.Add(ny); nrm.Add(nz);
        pos.Add(bx); pos.Add(by); pos.Add(bz); nrm.Add(nx); nrm.Add(ny); nrm.Add(nz);
        pos.Add(cx); pos.Add(cy); pos.Add(cz); nrm.Add(nx); nrm.Add(ny); nrm.Add(nz);
    }

    // Octaedro esticado (cristal): 8 faces em losango, anel no plano y=cy inclinado no eixo Z.
    static void Octa(List<float> pos, List<float> nrm, float cx, float cy, float cz, float radius, float up, float down, float tilt)
    {
        var rx = MathF.Cos(tilt) * radius;
        var rz = MathF.Sin(tilt) * radius;
        void Up(float ax, float az, float bx, float bz) =>
            Tri(pos, nrm, cx, cy + up, cz, cx + ax, cy, cz + az, cx + bx, cy, cz + bz);
        void Down(float ax, float az, float bx, float bz) =>
            Tri(pos, nrm, cx, cy - down, cz, cx + bx, cy, cz + bz, cx + ax, cy, cz + az);
        Up(rx, 0, 0, rz); Up(0, rz, -rx, 0); Up(-rx, 0, 0, -rz); Up(0, -rz, rx, 0);
        Down(rx, 0, 0, rz); Down(0, rz, -rx, 0); Down(-rx, 0, 0, -rz); Down(0, -rz, rx, 0);
    }

    static void Box(List<float> pos, List<float> nrm, float cx, float cy, float cz, float w, float h, float d, float yaw)
    {
        var c = MathF.Cos(yaw); var s = MathF.Sin(yaw);
        (float X, float Y, float Z) P(float x, float y, float z) => (cx + x * c - z * s, cy + y, cz + x * s + z * c);
        var h2 = h / 2f;
        var a = P(-w / 2, -h2, -d / 2); var b = P(w / 2, -h2, -d / 2); var cc = P(w / 2, -h2, d / 2); var dd = P(-w / 2, -h2, d / 2);
        var e = P(-w / 2, h2, -d / 2); var f = P(w / 2, h2, -d / 2); var g = P(w / 2, h2, d / 2); var h3 = P(-w / 2, h2, d / 2);
        Tri(pos, nrm, a.Item1, a.Item2, a.Item3, b.Item1, b.Item2, b.Item3, cc.Item1, cc.Item2, cc.Item3);
        Tri(pos, nrm, a.Item1, a.Item2, a.Item3, cc.Item1, cc.Item2, cc.Item3, dd.Item1, dd.Item2, dd.Item3);
        Tri(pos, nrm, e.Item1, e.Item2, e.Item3, g.Item1, g.Item2, g.Item3, f.Item1, f.Item2, f.Item3);
        Tri(pos, nrm, e.Item1, e.Item2, e.Item3, h3.Item1, h3.Item2, h3.Item3, g.Item1, g.Item2, g.Item3);
        Tri(pos, nrm, a.Item1, a.Item2, a.Item3, e.Item1, e.Item2, e.Item3, f.Item1, f.Item2, f.Item3);
        Tri(pos, nrm, a.Item1, a.Item2, a.Item3, f.Item1, f.Item2, f.Item3, b.Item1, b.Item2, b.Item3);
        Tri(pos, nrm, dd.Item1, dd.Item2, dd.Item3, g.Item1, g.Item2, g.Item3, h3.Item1, h3.Item2, h3.Item3);
        Tri(pos, nrm, dd.Item1, dd.Item2, dd.Item3, cc.Item1, cc.Item2, cc.Item3, g.Item1, g.Item2, g.Item3);
        Tri(pos, nrm, b.Item1, b.Item2, b.Item3, f.Item1, f.Item2, f.Item3, g.Item1, g.Item2, g.Item3);
        Tri(pos, nrm, b.Item1, b.Item2, b.Item3, g.Item1, g.Item2, g.Item3, cc.Item1, cc.Item2, cc.Item3);
        Tri(pos, nrm, a.Item1, a.Item2, a.Item3, h3.Item1, h3.Item2, h3.Item3, e.Item1, e.Item2, e.Item3);
        Tri(pos, nrm, a.Item1, a.Item2, a.Item3, dd.Item1, dd.Item2, dd.Item3, h3.Item1, h3.Item2, h3.Item3);
    }

    static void Cone(List<float> pos, List<float> nrm, float cx, float cy, float cz, float radius, float height, int sides, float yaw = 0)
    {
        for (var i = 0; i < sides; i++)
        {
            var a0 = yaw + i * MathF.PI * 2 / sides;
            var a1 = yaw + (i + 1) * MathF.PI * 2 / sides;
            Tri(pos, nrm,
                cx, cy + height, cz,
                cx + MathF.Cos(a0) * radius, cy, cz + MathF.Sin(a0) * radius,
                cx + MathF.Cos(a1) * radius, cy, cz + MathF.Sin(a1) * radius);
        }
    }

    static void BuildCrystal(List<float> pos, List<float> nrm, Rng rng, float hue)
    {
        // Rocha-base achatada + 1–3 cristais inclinados; tom pela matiz do prompt.
        Octa(pos, nrm, 0, 0.16f, 0, 0.42f, 0.10f, 0.16f, 0);
        var count = 1 + (int)(rng.Next() * 3);
        for (var i = 0; i < count; i++)
        {
            var ang = rng.Next() * MathF.PI * 2;
            var dist = 0.08f + rng.Next() * 0.12f;
            Octa(pos, nrm,
                MathF.Cos(ang) * dist, 0.18f + rng.Next() * 0.1f, MathF.Sin(ang) * dist,
                0.10f + rng.Next() * 0.08f, 0.5f + rng.Next() * 0.6f, 0.10f,
                (rng.Next() - 0.5f) * 0.7f);
        }
    }

    static void BuildTotem(List<float> pos, List<float> nrm, Rng rng, float hue)
    {
        var y = 0f;
        var layers = 3 + (int)(rng.Next() * 3);
        for (var i = 0; i < layers; i++)
        {
            var w = 0.42f - i * 0.06f;
            var h = 0.22f + rng.Next() * 0.16f;
            Box(pos, nrm, (rng.Next() - 0.5f) * 0.05f, y + h / 2, (rng.Next() - 0.5f) * 0.05f, w, h, w, rng.Next() * MathF.PI);
            y += h * 0.92f;
        }
        Cone(pos, nrm, 0, y, 0, 0.24f, 0.3f, 5, rng.Next() * MathF.PI);
    }

    static void BuildFlower(List<float> pos, List<float> nrm, Rng rng, float hue)
    {
        var stemH = 0.5f + rng.Next() * 0.4f;
        // caule hexagonal fino (cascata de cones invertidos dá o tubo)
        Cone(pos, nrm, 0, 0, 0, 0.05f, stemH, 6);
        var petals = 5 + (int)(rng.Next() * 3);
        for (var i = 0; i < petals; i++)
        {
            var ang = i * MathF.PI * 2 / petals + rng.Next() * 0.2f;
            var px = MathF.Cos(ang) * 0.16f;
            var pz = MathF.Sin(ang) * 0.16f;
            Octa(pos, nrm, px, stemH + 0.05f, pz, 0.14f, 0.06f, 0.12f, 0.9f + rng.Next() * 0.2f);
        }
        Octa(pos, nrm, 0, stemH + 0.06f, 0, 0.10f, 0.12f, 0.06f, 0);
    }

    static (float R, float G, float B) Hsl(float h, float s, float l)
    {
        var c = (1 - MathF.Abs(2 * l - 1)) * s;
        var x = c * (1 - MathF.Abs((h * 6 % 2) - 1));
        var m = l - c / 2;
        return (h * 6) switch
        {
            < 1 => (c + m, x + m, m),
            < 2 => (x + m, c + m, m),
            < 3 => (m, c + m, x + m),
            < 4 => (m, x + m, c + m),
            < 5 => (x + m, m, c + m),
            _ => (c + m, m, x + m),
        };
    }

    // Empacota glTF 2.0 binário: header + chunk JSON + chunk BIN (mesh não indexado).
    static byte[] Glb(float[] positions, float[] normals, float r, float g, float b)
    {
        var posBytes = new byte[positions.Length * 4];
        var nrmBytes = new byte[normals.Length * 4];
        for (var i = 0; i < positions.Length; i++) Buffer.BlockCopy(positions, i * 4, posBytes, i * 4, 4);
        for (var i = 0; i < normals.Length; i++) Buffer.BlockCopy(normals, i * 4, nrmBytes, i * 4, 4);

        float minX = float.MaxValue, minY = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, maxZ = float.MinValue;
        for (var i = 0; i < positions.Length; i += 3)
        {
            minX = MathF.Min(minX, positions[i]); maxX = MathF.Max(maxX, positions[i]);
            minY = MathF.Min(minY, positions[i + 1]); maxY = MathF.Max(maxY, positions[i + 1]);
            minZ = MathF.Min(minZ, positions[i + 2]); maxZ = MathF.Max(maxZ, positions[i + 2]);
        }
        var vertexCount = positions.Length / 3;
        var doc = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "UltimaServer procedural" },
            ["scene"] = 0,
            ["scenes"] = new JsonArray { new JsonObject { ["nodes"] = new JsonArray { 0 } } },
            ["nodes"] = new JsonArray { new JsonObject { ["mesh"] = 0, ["name"] = "generated" } },
            ["meshes"] = new JsonArray
            {
                new JsonObject
                {
                    ["name"] = "gen",
                    ["primitives"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1 },
                            ["material"] = 0
                        }
                    }
                }
            },
            ["materials"] = new JsonArray
            {
                new JsonObject
                {
                    ["pbrMetallicRoughness"] = new JsonObject
                    {
                        ["baseColorFactor"] = new JsonArray { Math.Round(r, 4), Math.Round(g, 4), Math.Round(b, 4), 1 },
                        ["metallicFactor"] = 0, ["roughnessFactor"] = 0.85
                    },
                    ["doubleSided"] = true
                }
            },
            ["accessors"] = new JsonArray
            {
                new JsonObject
                {
                    ["bufferView"] = 0, ["componentType"] = 5126, ["count"] = vertexCount, ["type"] = "VEC3",
                    ["min"] = new JsonArray { minX, minY, minZ }, ["max"] = new JsonArray { maxX, maxY, maxZ }
                },
                new JsonObject { ["bufferView"] = 1, ["componentType"] = 5126, ["count"] = vertexCount, ["type"] = "VEC3" }
            },
            ["bufferViews"] = new JsonArray
            {
                new JsonObject { ["buffer"] = 0, ["byteOffset"] = 0, ["byteLength"] = posBytes.Length, ["target"] = 34962 },
                new JsonObject { ["buffer"] = 0, ["byteOffset"] = posBytes.Length, ["byteLength"] = nrmBytes.Length, ["target"] = 34962 }
            },
            ["buffers"] = new JsonArray { new JsonObject { ["byteLength"] = posBytes.Length + nrmBytes.Length } }
        };

        var pad = 4 - (posBytes.Length + nrmBytes.Length) % 4;
        if (pad == 4) pad = 0;
        var binLength = posBytes.Length + nrmBytes.Length + pad;
        var json = Encoding.UTF8.GetBytes(doc.ToJsonString(J.Opts));
        var jsonPad = 4 - json.Length % 4; if (jsonPad == 4) jsonPad = 0;
        var jsonChunk = json.Length + jsonPad;
        var binStart = 12 + 8 + jsonChunk;
        var total = binStart + 8 + binLength;

        var glb = new byte[total];
        BinaryPrimitivesWriteUInt32(glb, 0, 0x46546C67);
        BinaryPrimitivesWriteUInt32(glb, 4, 2);
        BinaryPrimitivesWriteUInt32(glb, 8, (uint)total);
        BinaryPrimitivesWriteUInt32(glb, 12, (uint)jsonChunk);
        BinaryPrimitivesWriteUInt32(glb, 16, 0x4E4F534A);
        Array.Copy(json, 0, glb, 20, json.Length);
        for (var i = 0; i < jsonPad; i++) glb[20 + json.Length + i] = (byte)' ';
        BinaryPrimitivesWriteUInt32(glb, binStart, (uint)binLength);
        BinaryPrimitivesWriteUInt32(glb, binStart + 4, 0x004E4942);
        Array.Copy(posBytes, 0, glb, binStart + 8, posBytes.Length);
        Array.Copy(nrmBytes, 0, glb, binStart + 8 + posBytes.Length, nrmBytes.Length);
        return glb;
    }

    static void BinaryPrimitivesWriteUInt32(byte[] buf, int offset, uint value)
    {
        buf[offset] = (byte)value;
        buf[offset + 1] = (byte)(value >> 8);
        buf[offset + 2] = (byte)(value >> 16);
        buf[offset + 3] = (byte)(value >> 24);
    }

    /// <summary>PRNG determinístico mínimo (xorshift) — mesmo prompt+seed, mesmo modelo.</summary>
    struct Rng(uint seed)
    {
        uint _s = seed == 0 ? 0x9E3779B9 : seed;
        public float Next()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return (_s & 0xFFFFFF) / 16777215f;
        }
    }
}
