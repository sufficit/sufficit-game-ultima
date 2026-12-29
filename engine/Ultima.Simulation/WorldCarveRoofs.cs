using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The rock slabs over excavations that lie below all the ground around them. They stop the camera, not the player.
/// It uses no renderer type; a view draws each slab where it stands.
/// </summary>
internal sealed class WorldCarveRoofs
{
    internal const float Thickness = .5f;
    internal const int Sides = 24;
    private readonly List<WorldCarveRoof> _roofs = [];

    internal IReadOnlyList<WorldCarveRoof> All => _roofs;

    /// <summary>Replaces the roofs with those of these excavations, all shown.</summary>
    internal void Sync(IEnumerable<WorldEditOp> carves, TerrainSurface surface)
    {
        _roofs.Clear();
        foreach (var op in carves)
        {
            if (!double.IsFinite(op.X + op.Z + op.R + op.Y1) || op.R <= 0 || !surface.CanCoverCarve(op.X, op.Z, op.R, op.Y1)) continue;
            var radius = (float)op.R;
            _roofs.Add(new(op.ResourceId("roof"), radius, new((float)op.X, (float)(op.Y1 + Thickness / 2), (float)-op.Z), Slab(radius)));
        }
    }

    internal void Refresh(IReadOnlySet<string> collected)
    {
        foreach (var roof in _roofs) roof.Shown = !collected.Contains(roof.Id);
    }

    /// <summary>Adds the roofs in the garden to what the camera must not look through.</summary>
    internal void AddTo(PlayerObstacles obstacles)
    {
        foreach (var roof in _roofs)
            if (roof.Shown) obstacles.AddCameraBlocker(roof.Shape, roof.Translation, Quaternion.Identity, Vector3.One);
    }

    // A closed cylinder centred on the origin.
    private static ObstacleShape Slab(float radius)
    {
        const float Half = Thickness / 2;
        var triangles = new List<Vector3>(Sides * 12);
        Vector3 bottom = new(0, -Half, 0), top = new(0, Half, 0);
        for (var i = 0; i < Sides; i++)
        {
            Vector3 a = Rim(i, -Half), b = Rim(i + 1, -Half), c = Rim(i + 1, Half), d = Rim(i, Half);
            triangles.AddRange([a, b, c, a, c, d, bottom, a, b, top, c, d]);
        }
        return new(triangles);

        Vector3 Rim(int side, float y)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * side / Sides);
            return new(cos * radius, y, sin * radius);
        }
    }
}
