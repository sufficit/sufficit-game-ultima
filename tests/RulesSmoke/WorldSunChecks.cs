using System.Numerics;
using Sufficit.Graphics;
using Ultima.Terrain;

internal static class WorldSunChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // The renderer reads a light node's travel direction as its local -Z carried through the node's rotation, so the
        // rotation must send -Z along the sunlight on a proper turn, whatever the direction (zenith, horizon, sign flips).
        foreach (var travel in new[] { new Vector3(0, -1, 0), new Vector3(.7f, -.8f, .3f), new Vector3(-.6f, -.1f, .8f), new Vector3(0, 1, 0), new Vector3(1, 0, 0) })
        {
            // The scene node as the game builds it, read the way the renderer reads a light's direction.
            var node = new Node("sun") { Light = new Light { Kind = LightKind.Directional }, Rotation = WorldSun.Rotation(travel * 2.7f) };
            var direction = Vector3.Normalize(Vector3.TransformNormal(-Vector3.UnitZ, node.WorldMatrix));
            check($"the scene's sun node shines along {travel}", Vector3.Distance(direction, Vector3.Normalize(travel)) < 1e-5f);
            var rotation = Matrix4x4.CreateFromQuaternion(WorldSun.Rotation(travel * 2.7f));
            var (side, above, back) = (Vector3.TransformNormal(Vector3.UnitX, rotation),
                Vector3.TransformNormal(Vector3.UnitY, rotation), Vector3.TransformNormal(Vector3.UnitZ, rotation));
            check($"the sun node shines along {travel}: local -Z is the travel direction, on a proper rotation",
                Vector3.Distance(-back, Vector3.Normalize(travel)) < 1e-5f &&
                MathF.Abs(side.Length() - 1) < 1e-5f && MathF.Abs(above.Length() - 1) < 1e-5f && MathF.Abs(back.Length() - 1) < 1e-5f &&
                MathF.Abs(Vector3.Dot(side, back)) < 1e-5f && MathF.Abs(Vector3.Dot(above, back)) < 1e-5f &&
                MathF.Abs(Vector3.Dot(side, above)) < 1e-5f && Vector3.Dot(side, Vector3.Cross(above, back)) > .999f);
        }

        // The sun low in the sky (noon in a winter garden, or morning and evening) keeps the node's up above the horizon.
        var low = Matrix4x4.CreateFromQuaternion(WorldSun.Rotation(new(-.6f, -.1f, .8f)));
        check("a low sun keeps the light node's up pointing up", Vector3.TransformNormal(Vector3.UnitY, low).Y > .9f);
    }
}
