using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private sealed class CastMember
    {
        internal WorldCastLabel? Shown;
        internal readonly WorldCastPose Pose = new();
        internal bool Portrait, Sheltered;
        internal GraphicsCastSkin? Skin;
        internal WorldCastStyle Style;
        internal bool SkinAttempted;
    }
}
