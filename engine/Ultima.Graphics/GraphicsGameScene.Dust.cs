namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private WorldDustSettings _dustSettings = WorldDustSettings.Standard;

    /// <summary>Applies the player's dust settings to the steps and to the dust already built.</summary>
    private void SetDust(string json)
    {
        _dustSettings = WorldDustSettings.Read(json);
        _world.Footsteps.ConfigureDust(_dustSettings.Intensity, _dustSettings.Spread, _dustSettings.Variation);
        _dust?.Configure(_dustSettings.Intensity, _dustSettings.Variation);
    }

    // The settings usually arrive before the first step builds the dust.
    private GraphicsStepDust NewDust()
    {
        var dust = new GraphicsStepDust(Scene);
        dust.Configure(_dustSettings.Intensity, _dustSettings.Variation);
        return dust;
    }
}
