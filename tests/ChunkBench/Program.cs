using System.Diagnostics; using Ultima.Terrain;
var s = new TerrainSurface(); var p = new TerrainPalette(s);
foreach (var texels in new[] { 128, 256 }) {
 for (int round = 0; round < 4; round++) {
  double mesh = 0, pal = 0, splat = 0, worst = 0; int n = 0;
  for (int x = -4; x <= 4; x++) for (int z = -4; z <= 4; z++) {
   var t0 = Stopwatch.GetTimestamp(); TerrainMesh.Build(s, x, z);
   var t1 = Stopwatch.GetTimestamp(); var planes = p.Rasterize(x, z, texels, 4, true);
   var t2 = Stopwatch.GetTimestamp(); TerrainGroundSplat.Weights(planes, texels + 8, true, false);
   var t3 = Stopwatch.GetTimestamp();
   double k = 1000.0 / Stopwatch.Frequency; mesh += (t1-t0)*k; pal += (t2-t1)*k; splat += (t3-t2)*k; worst = Math.Max(worst, (t3-t0)*k); n++;
  }
  Console.WriteLine($"texels={texels} round={round} mesh={mesh/n:F2} palette={pal/n:F2} splat={splat/n:F2} worst={worst:F2} ms");
 }
}
