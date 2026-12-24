namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Density preset (0–2), near range (%), projected shadows (0/1), ambient light (%), SSAO (%) and the switches.
    internal bool ApplyGraphicsOptions(int density, int near, int shadows, int ambient, int occlusion, int features)
    {
        if (density is < 0 or > 2 || near is < 20 or > 150 || shadows is < 0 or > 1 ||
            ambient is < 0 or > 150 || occlusion is < 0 or > 100 ||
            features < 0 || features > (int)GraphicsFeatures.All)
            return false;

        ApplyFeatures((GraphicsFeatures)features);
        ApplyGrassOptions(density * 50, near);
        if ((_projectedShadows, _ambientPercent, _occlusionPercent) != (shadows == 1, ambient, occlusion))
        {
            (_projectedShadows, _ambientPercent, _occlusionPercent) = (shadows == 1, ambient, occlusion);
            if (_interior is { } interior && _renderer is not null) ApplyInteriorLighting(_renderer.Lighting, interior.Background);
            else _lighting.ResetSky();
        }
        return true;
    }
}
