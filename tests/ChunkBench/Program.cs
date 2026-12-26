#pragma warning disable CA1416
using System.Diagnostics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Formats.Gltf;
using Ultima.Models.Core;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

var ground = new WorldGround();
var q = WorldTerrainQuality.GrassValues(Humanoid.ResolveBody(null).Species, "dense", true, "", 50, 100, 100);
Console.WriteLine("quality=" + string.Join(" ", q));
double At(double x, double z) => ground.VisibleHeight(x, z, true, double.NaN, .5);
var k = 1000.0 / Stopwatch.Frequency;
var material = new Material { Name = "bench" };
var strip = GltfReader.Read(File.ReadAllBytes("assets/glb/flora.lawn-strip.glb"));
var primitive = strip.Nodes.SelectMany(n => n.Traverse()).SelectMany(n => n.Mesh?.Primitives ?? []).First();
var template = GraphicsGrassTile.PrepareLawn(primitive, primitive.TexCoords[0]);

// "engine" is the bytes builder alone; "node" repeats it and adds the conversion into the library mesh.
void Run(string name, int span, Func<int, int, double[]?> sample, Func<double[]?, int> engine, Func<double[]?, object> node)
{
    for (var round = 0; round < 4; round++)
    {
        double s = 0, e = 0, m = 0, worst = 0; long bytes = 0, allocated = 0; var n = 0;
        for (var x = -span; x <= span; x++) for (var z = -span; z <= span; z++)
        {
            var t0 = Stopwatch.GetTimestamp();
            var samples = sample(x, z);
            var t1 = Stopwatch.GetTimestamp();
            if (samples is { Length: 0 }) continue;
            cx = x; cz = z;
            bytes += engine(samples);
            var t2 = Stopwatch.GetTimestamp();
            var a = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(node(samples));
            var t3 = Stopwatch.GetTimestamp();
            allocated += GC.GetAllocatedBytesForCurrentThread() - a;
            s += (t1 - t0) * k; e += (t2 - t1) * k; m += (t3 - t2) * k;
            worst = Math.Max(worst, (t1 - t0 + t3 - t2) * k); n++;
        }
        n = Math.Max(n, 1);
        Console.WriteLine($"{name} round={round} tiles={n} samples={s / n:F2} engine={e / n:F2} node={m / n:F2} convert={(m - e) / n:F2} worst={worst:F2} ms bytes={bytes / n} allocated={allocated / n}");
    }
}

Run("near", 5, (x, z) => ground.Palette.BuildGrassTile(x, z, (int)q[2], 400, 8),
    s => TerrainGrassModel.Build(s!, TerrainGrassModel.Tier.Compact, At).Length, s => GraphicsGrassTile.Build("t", s!, material, At));
Run("far", 5, (x, z) => ground.Palette.BuildGrassTile(x, z, (int)q[3], 400, 24),
    s => TerrainGrassModel.Build(s!, TerrainGrassModel.Tier.Far, At).Length, s => GraphicsGrassTile.BuildFar("t", s!, material, At));
Run("lawn", 5, (x, z) => ground.Palette.BuildGrassTile(x, z, (int)q[5], 400, 4),
    s => TerrainLawn.Build(template, s!, At).Length, s => GraphicsGrassTile.BuildLawn("t", template, s!, material, At));
Run("chunk", 3, (_, _) => null, _ => ground.BuildChunk(cx, cz).Length,
    _ => GraphicsGameScene.ChunkMesh(ground.BuildChunk(cx, cz), material, "c"));

partial class Program { static int cx, cz; }
