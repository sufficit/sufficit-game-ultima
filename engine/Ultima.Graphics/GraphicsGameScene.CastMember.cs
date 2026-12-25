using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private sealed class CastMember
    {
        internal string? Name, Caption, Badge;
        internal string Task = "", State = "idle";
        internal DateTimeOffset? Since;
        internal int Age = -1;
        internal Vector3? Desk;
        internal Node? Line;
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
