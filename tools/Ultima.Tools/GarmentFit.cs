using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>
/// Fits the trousers to the legs and brings the shirt hem in over them, in the rest pose. Only
/// vertex positions and normals of the two garments change; topology, weights and the body stay.
/// Run the garment bake afterwards so the motion shapes follow the new surface.
/// </summary>
internal static partial class GarmentFit
{
    // Mean clearance in metres of the source trouser tubes, which the profile below replaces.
    private const double SourceClearance = .032;
    // Metres the shirt hem sits outside the trousers, and the half width that separates the
    // torso from the sleeves of the long-sleeve variant at hem height.
    private const double HemOverTrousers = .007, TorsoHalfWidth = .24;

    internal static int Run(Options options)
    {
        options.Validate(2, 2);
        var glb = new Glb(options.Arguments[0]);
        var body = Load(glb, "base");
        var boots = Load(glb, "outfit-boots");
        var bootClearance = boots.Points.Where(point => point.Y > .12).Max(point => Distance(body, point));

        // Height in metres and metres of cloth over the leg: wide enough at the cuff to fall over the
        // boot, fuller at the calf and thigh, closer at the knee and at the waist.
        (double Height, double Clearance)[] profile =
        [
            (.14, bootClearance + .008), (.24, .020), (.36, .016), (.50, .013), (.62, .017), (.80, .018), (.90, .014), (1.00, .011)
        ];

        var trousers = Load(glb, "outfit-trousers");
        for (var i = 0; i < trousers.Points.Length; i++)
        {
            var point = trousers.Points[i];
            var surface = Closest(body, point);
            var distance = Vector3.Distance(point, surface);
            if (distance < 1e-6f) continue;
            var wanted = Curve(profile, point.Y);
            // Never closer than the profile; cloth that stood further out, as at the crotch, keeps its share.
            var target = Math.Max(wanted, distance * wanted / SourceClearance);
            trousers.Points[i] = surface + (point - surface) * (float)(Math.Min(distance, target) / distance);
        }
        Store(glb, trousers);

        var shirt = Load(glb, "outfit-shirt");
        var moved = 0;
        for (var i = 0; i < shirt.Points.Length; i++)
        {
            var point = shirt.Points[i];
            var blend = 1 - Smooth(1.00, 1.12, point.Y);
            if (blend <= 0 || Math.Abs(point.X) > TorsoHalfWidth) continue;
            var surface = Closest(body, point);
            var distance = Vector3.Distance(point, surface);
            if (distance < 1e-6f) continue;
            var direction = (point - surface) / distance;
            var target = (RayDistance(trousers, surface, direction, .12f) ?? Curve(profile, point.Y)) + HemOverTrousers;
            var fitted = distance + (Math.Min(distance, Math.Max(target, .008)) - distance) * blend;
            if (fitted < distance - 1e-5) moved++;
            shirt.Points[i] = surface + direction * (float)fitted;
        }
        Store(glb, shirt);

        glb.Write(options.Arguments[1]);
        Console.WriteLine($"Fitted {trousers.Points.Length} trouser vertices and {moved} shirt hem vertices.");
        return 0;
    }

    /// <summary>
    /// Replaces a mesh's normals with area-weighted normals shared by every vertex at the same place and
    /// returns its vertex count. Positions, texture coordinates, weights and topology stay.
    /// </summary>
    internal static int SmoothNormals(Glb glb, string name)
    {
        var surface = Load(glb, name);
        Store(glb, surface);
        return surface.Points.Length;
    }

    private static Surface Load(Glb glb, string name)
    {
        var mesh = glb.Meshes.Single(mesh => mesh?["name"]?.GetValue<string>() == name)!;
        var primitive = mesh["primitives"]!.AsArray().Single()!;
        var attributes = primitive["attributes"]!;
        return new Surface(attributes["POSITION"]!.GetValue<int>(), attributes["NORMAL"]!.GetValue<int>(),
            glb.ReadVectors(attributes["POSITION"]!.GetValue<int>()), glb.ReadTriangleIndices(primitive["indices"]!.GetValue<int>()));
    }

    private static void Store(Glb glb, Surface surface)
    {
        glb.SetVectors(surface.Points, surface.Position);
        glb.SetVectors(Normals(surface), surface.Normal);
    }

    private static double Curve((double Height, double Clearance)[] profile, double height)
    {
        if (height <= profile[0].Height) return profile[0].Clearance;
        for (var i = 1; i < profile.Length; i++)
            if (height <= profile[i].Height)
                return profile[i - 1].Clearance + (profile[i].Clearance - profile[i - 1].Clearance) *
                    Smooth(profile[i - 1].Height, profile[i].Height, height);
        return profile[^1].Clearance;
    }

    private static double Smooth(double from, double to, double value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }
}
