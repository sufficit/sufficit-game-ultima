namespace Ultima.Terrain.Graphics;

/// <summary>
/// The effects and savings the player switches one by one in the Gráficos menu. The page sends them as one number, so
/// the values are fixed: GraphicsLevel.Switches lists them in this order.
/// </summary>
[Flags]
internal enum GraphicsFeatures
{
    DynamicResolution = 1, Fog = 2, Lanterns = 4, Bloom = 8, Footprints = 16, Grass = 32, Wind = 64,
    // The renderer reads these three when it is created, so they need a reload.
    LightFog = 128, LightShadows = 256, Multisampling = 512,
    // Camera shake, sound and vibration when a pushed load hits something.
    ImpactEffects = 1024,
    Standard = Multisampling - 1 | ImpactEffects, All = ImpactEffects * 2 - 1,
}
