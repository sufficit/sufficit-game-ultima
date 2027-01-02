using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private sealed class CastMember(WorldCastMember actor)
    {
        internal WorldCastMember Actor => actor;
        internal bool Portrait, Sheltered;
        internal GraphicsCastSkin? Skin;
        internal bool SkinAttempted;
    }
}
