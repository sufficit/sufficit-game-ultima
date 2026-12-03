using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    // Only the visible joints slide onto the cushion. The collision root stays on the open floor.
    internal void SeatCast(double slide, float drop)
    {
        var offset = new Vector3(0, -drop, (float)-slide);
        _upper.Translation = Flip(_pivots[_upper]) + offset;
        for (var side = 0; side < 2; side++)
        {
            _hips[side].Translation = Flip(_pivots[_hips[side]]) + offset;
            _elbows[side].Rotation = Euler(slide == 0 ? 0 : -.9, 0, 0);
        }
        if (slide == 0) return;
        Legs([-1.48, 1.5, 0, -1.48, 1.5, 0]);
        _shoulders[0].Rotation = _shoulders[1].Rotation = Euler(-.38, 0, 0);
    }
}
