namespace Ultima.Terrain;

// Everything one running world keeps between frames: its ground, light and weather, characters, scattered scenery,
// footsteps, lamps, build tool and draw pacing. Two worlds can exist side by side.
internal sealed class WorldSession
{
    internal WorldGround Ground { get; private set; } = new();
    internal WorldLighting Lighting { get; } = new();
    internal WorldSceneCast Cast { get; } = new();
    internal WorldFootsteps Footsteps { get; } = new();
    internal WorldLampReceivers LampReceivers { get; } = new();
    internal WorldBuildTool BuildTool { get; } = new();
    internal WorldFramePacing FramePacing { get; set; } = new(false, false);
    internal List<WorldShrubContact> ShrubContacts { get; } = [];
    internal List<TerrainLawnTemplate> LawnTemplates { get; } = [];
    internal TerrainCrowd? Crowd { get; set; }

    // One shoe sample against the drawn ground, the exposed dirt and the wind of this world; see WorldFootsteps.Touch.
    internal double[] TouchTrack(int shoe, double x, double y, double z, double east, double north, double wetness,
        double rain, double seconds, double windStrength) =>
        Footsteps.Touch(shoe, x, y, z, east, north, wetness, rain,
            (px, pz) => Ground.VisibleHeight(px, pz, true, double.NaN, 0),
            (px, py, pz) => Ground.Palette.DirtCoverage(px, py, pz),
            (px, pz) => { var wind = WorldWind.At(px, pz, seconds, windStrength); return (wind.East, wind.North); });

    // Replaces the ground only: the light, the characters and the registered scenery stay.
    internal void ResetGround(bool authored) => Ground = new(authored);
}
