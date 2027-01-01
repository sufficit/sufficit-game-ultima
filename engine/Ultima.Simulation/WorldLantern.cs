using System.Numerics;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// One lantern standing in the world: whether it shines now and how strongly. It uses no renderer type; the scene
/// only shows the result.
/// </summary>
internal sealed class WorldLantern
{
    /// <summary>How far above the top of its post the light of a lantern hangs, in metres.</summary>
    internal const double LightRise = .17;
    /// <summary>Height of the flame in the stone lantern's model, in metres.</summary>
    internal const float StoneFlameHeight = 1.13f;
    /// <summary>The colour of the light the stone lantern's flame gives.</summary>
    internal static Vector3 StoneColour { get; } = new(1, .72f, .4f);
    // A warm light of ordinary garden strength.
    private const double StoneLumens = 2200, StoneRgb = 0xffb866;
    private const string GardenAsset = "prop.lantern", StoneAsset = "prop.stone-lantern";
    private readonly double[] _settings;
    private readonly double _x, _z;
    private bool _stone;

    /// <param name="settings">The settings, as <see cref="WorldLanterns"/> lays them out.</param>
    /// <param name="x">Place on the ground.</param>
    /// <param name="z">Place on the ground.</param>
    internal WorldLantern(ReadOnlySpan<double> settings, double x, double z) => (_settings, _x, _z) = (settings.ToArray(), x, z);

    /// <summary>The lantern a placement of the server's map is, or null when the object gives no light.</summary>
    internal static WorldLantern? Of(string asset, JsonElement placement)
    {
        if (asset == StoneAsset) return Stone(Number(placement, "x"), Number(placement, "z"));
        if (asset != GardenAsset) return null;
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        WorldLanterns.Settings(placement, settings);
        return new(settings, Number(placement, "x"), Number(placement, "z"));
    }

    /// <summary>Height of its post, in metres.</summary>
    internal float Pole => (float)_settings[0];

    /// <summary>The colour of its light as the packed 0xRRGGBB setting.</summary>
    internal int Rgb => (int)_settings[1];

    /// <summary>The colour of its light.</summary>
    internal Vector3 Colour => _stone ? StoneColour : WorldLanternLook.Light(Rgb);

    /// <summary>How high its light hangs above its foot, in metres at scale 1.</summary>
    internal float LightHeight => _stone ? StoneFlameHeight : WorldLanternShape.GlassCenter(Pole);

    /// <summary>Whether it shines now.</summary>
    internal bool Shines { get; private set; }

    /// <summary>Strength of its light now, in candela; 0 when it does not shine.</summary>
    internal float Candela { get; private set; }

    /// <summary>The stone lantern, whose flame always burns.</summary>
    internal static WorldLantern Stone(double x, double z)
    {
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        WorldLanterns.Settings(StoneFlameHeight - LightRise, StoneRgb, double.NaN, StoneLumens, double.NaN, double.NaN, settings);
        return new(settings, x, z) { _stone = true };
    }

    private static double Number(JsonElement placement, string name) =>
        placement.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;

    /// <summary>
    /// Candela per unit of intensity at a daylight level: <paramref name="night"/> in the dark, that times
    /// <paramref name="dayRatio"/> by day.
    /// </summary>
    internal double Scale(float night, float dayRatio, double daylight) =>
        WorldLanterns.Scale(night, night * dayRatio, daylight, _settings[0] + LightRise);

    /// <summary>
    /// Decides the light of this moment. <paramref name="allowed"/> is off when the player turned lantern light off;
    /// <paramref name="avatars"/> holds (x, z) pairs.
    /// </summary>
    internal void Advance(bool allowed, float night, float dayRatio, double daylight, ReadOnlySpan<double> avatars)
    {
        Shines = allowed && WorldLanterns.Active(_settings[5], _settings[3], _settings[2], _settings[4], _x, _z, avatars);
        Candela = Shines ? (float)WorldLanterns.Intensity(_settings[3], _settings[2]) * (float)Scale(night, dayRatio, daylight) : 0;
    }
}
