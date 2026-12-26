using System.Diagnostics;
using Ultima.Models.Core;
using Ultima.Terrain;

var ground = new WorldGround();
var q = WorldTerrainQuality.GrassValues(Humanoid.ResolveBody(null).Species, "dense", true, "", 50, 100, 100);
Console.WriteLine("quality=" + string.Join(" ", q));
double At(double x, double z) => ground.VisibleHeight(x, z, true, double.NaN, .5);
var k = 1000.0 / Stopwatch.Frequency;
foreach (var (name, size, div, tier) in new[] {
    ("near", 8, (int)q[2], TerrainGrassModel.Tier.Compact),
    ("far", 24, (int)q[3], TerrainGrassModel.Tier.Far),
    ("lawn-samples-only", 4, (int)q[5], (TerrainGrassModel.Tier)(-1)) })
for (var round = 0; round < 4; round++)
{
    double samplesMs = 0, modelMs = 0, worst = 0; int n = 0; long bytes = 0;
    for (var x = -5; x <= 5; x++) for (var z = -5; z <= 5; z++)
    {
        var t0 = Stopwatch.GetTimestamp();
        var s = ground.Palette.BuildGrassTile(x, z, div, 400, size);
        var t1 = Stopwatch.GetTimestamp();
        if (s.Length > 0 && (int)tier >= 0) bytes += TerrainGrassModel.Build(s, tier, At).Length;
        var t2 = Stopwatch.GetTimestamp();
        if (s.Length == 0) continue;
        samplesMs += (t1 - t0) * k; modelMs += (t2 - t1) * k; worst = Math.Max(worst, (t2 - t0) * k); n++;
    }
    n = Math.Max(n, 1);
    Console.WriteLine($"{name} round={round} tiles={n} samples={samplesMs / n:F2} model={modelMs / n:F2} worst={worst:F2} ms bytes={bytes / n}");
}
