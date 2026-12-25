using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private sealed class CastMember
    {
        internal string? Name, Caption, Badge;
        internal SceneSeat? Seat;
        internal bool Portrait, Sheltered;
        internal float Drop;
        internal GraphicsCastStance Stance = GraphicsCastStance.For(null), NextStance = GraphicsCastStance.For(null);
        internal double StanceX, StanceZ, StanceYaw, StanceWeight;
        internal GraphicsCastSkin? Skin;
        internal GraphicsCastStyle Style;
        internal bool SkinAttempted;
    }
}
