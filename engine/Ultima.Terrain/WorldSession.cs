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

    // Replaces the ground only: the light, the characters and the registered scenery stay.
    internal void ResetGround(bool authored) => Ground = new(authored);
}
