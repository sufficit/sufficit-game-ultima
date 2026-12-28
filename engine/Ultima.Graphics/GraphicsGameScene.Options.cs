namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Density preset (0–2), near range (%), projected shadows (0/1), ambient light (%), SSAO (%), the switches, sharpening (%),
    // bloom (%, 100 is the standard glow) and depth of field (%), which focuses on the camera's target.
    internal bool ApplyGraphicsOptions(int density, int near, int shadows, int ambient, int occlusion, int features, int sharpness, int bloom, int depthOfField)
    {
        if (density is < 0 or > 2 || near is < 20 or > 150 || shadows is < 0 or > 1 ||
            ambient is < 0 or > 150 || occlusion is < 0 or > 100 || sharpness is < 0 or > 100 || bloom is < 0 or > 200 || depthOfField is < 0 or > 100 ||
            features < 0 || features > (int)GraphicsFeatures.All)
            return false;

        _bloomPercent = bloom;
        ApplyFeatures((GraphicsFeatures)features);
        _depthOfField = depthOfField / 100f;
        if (_renderer is { } renderer) renderer.Lighting.Sharpness = sharpness / 100f;
        ApplyGrassOptions(density * 50, near);
        if ((_projectedShadows, _ambientPercent, _occlusionPercent) != (shadows == 1, ambient, occlusion))
        {
            (_projectedShadows, _ambientPercent, _occlusionPercent) = (shadows == 1, ambient, occlusion);
            if (_interior is { } interior && _renderer is not null) ApplyInteriorLighting(_renderer.Lighting, interior.Background);
            else _lighting.ResetSky();
        }
        return true;
    }

    // The measurement of ?debugView=<number> (and ?overdraw=1): what the scene shader writes instead of the lit colour, by
    // the library's stable numbers. Anything else shows the lit scene.
    private void ShowDebugView(string number)
    {
        if (_renderer is not { } renderer) return;
        var view = int.TryParse(number, out var value) ? (Sufficit.Graphics.WebGpu.DebugView)value : default;
        renderer.Lighting.DebugView = Enum.IsDefined(view) ? view : Sufficit.Graphics.WebGpu.DebugView.None;
    }
}
