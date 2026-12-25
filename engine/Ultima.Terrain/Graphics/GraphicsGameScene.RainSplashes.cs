namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private GraphicsRainSplashes? _splashes;

    private GraphicsRainSplashes RainSplashes => _splashes ??= new(Scene);

    private void AdvanceRainSplashes()
    {
        if (_renderer is { } renderer) RainSplashes.Advance(_now / 1000, Scene.Weather.Rain, renderer.Camera.Position);
    }
}
