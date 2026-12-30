using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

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
        internal readonly WorldCastPose Pose = new();
        internal bool Portrait, Sheltered;
        internal GraphicsCastSkin? Skin;
        internal GraphicsCastStyle Style;
        internal bool SkinAttempted;
    }
}
