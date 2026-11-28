using System.Numerics;

namespace Ultima.Terrain;

internal sealed partial class TerrainVolumes
{
    internal sealed class Tunnel(Vector3[] points, float radius)
    {
        private readonly float _minX = points.Min(p => p.X) - radius - 0.5f;
        private readonly float _maxX = points.Max(p => p.X) + radius + 0.5f;
        private readonly float _minZ = points.Min(p => p.Z) - radius - 0.5f;
        private readonly float _maxZ = points.Max(p => p.Z) + radius + 0.5f;
        internal readonly float MinY = points.Min(p => p.Y) - radius - 0.5f;
        internal readonly float MaxY = points.Max(p => p.Y) + radius + 0.5f;

        internal bool Intersects(double minX, double minZ, double maxX, double maxZ)
            => minX <= _maxX && maxX >= _minX && minZ <= _maxZ && maxZ >= _minZ;

        // União de cápsulas entre os pontos do trajeto. A seção tem piso firme
        // na parte inferior e arredondamento nas paredes e no teto.
        internal double Distance(double x, double y, double z)
        {
            var best = double.PositiveInfinity;
            for (var i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var dx = b.X - a.X;
                var dz = b.Z - a.Z;
                var along = Math.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / Math.Max(1e-9, dx * dx + dz * dz), 0, 1);
                var u = x - a.X - dx * along;
                var v = z - a.Z - dz * along;
                var h = y - a.Y - (b.Y - a.Y) * along;
                var curved = Math.Sqrt(u * u + v * v + h * h) - radius;
                var flatFloor = -h - radius * 0.65;
                best = Math.Min(best, Math.Max(curved, flatFloor));
            }
            return best;
        }
    }
}
