using System.Numerics;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// Where an object of the map stands (renderer axes, Z mirrored), how it is turned and sized, and its tint, read from
/// the server's placement. It uses no renderer type.
/// </summary>
internal readonly record struct WorldPlacementPose(Vector3 Translation, Quaternion Rotation, Vector3 Scale, int Tint)
{
    /// <summary>
    /// Reads a placement. <paramref name="modelHeight"/> is the model's height at scale 1, which a height in metres
    /// replaces; NaN ignores that height. Without a height of its own the object stands on <paramref name="ground"/>.
    /// </summary>
    internal static WorldPlacementPose Read(JsonElement placement, double modelHeight, Func<double, double, double> ground)
    {
        var parameters = placement.TryGetProperty("parameters", out var values) ? values : default;
        var transform = WorldPlacementTransform.Resolve(Number(placement, "scale"), Number(placement, "rot"),
            Number(parameters, "scaleX"), Number(parameters, "scaleY"), Number(parameters, "scaleZ"), Number(parameters, "heightM"),
            Number(parameters, "tintRgb"), Number(parameters, "rotationY"), modelHeight);
        double x = Number(placement, "x"), y = Number(placement, "y"), z = Number(placement, "z");
        var foot = double.IsFinite(y) && y != 0 ? y : ground(x, z);
        return new(new((float)x, (float)(foot - .02), (float)-z),
            Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-transform[3]),
            new((float)transform[0], (float)transform[1], (float)transform[2]), (int)transform[4]);
    }

    private static double Number(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
