using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The object in the player's hands: the engine's state of it and what the scene needs to show or return it.
    private sealed class Held(WorldCarryItem<GraphicsScatterSet> item)
    {
        internal WorldCarryItem<GraphicsScatterSet> Item { get; } = item;
        internal PlayerCarry Carry { get; } = new(item.HalfX, item.HalfZ, item.Height, item.Bottom);
        internal bool Attached => Drag is not null || Carry.Attached;
        internal bool Uprooted { get; set; }
        internal bool WasMoved { get; set; }
        internal Vector3 From { get; set; }
        internal Quaternion FromRotation { get; set; }

        /// <summary>The engine's state of an object pushed or pulled on the ground, or null when it is lifted.</summary>
        internal PlayerDrag? Drag { get; init; }

        /// <summary>The clicked point of a drag, in renderer space.</summary>
        internal Vector3? Contact { get; init; }

        /// <summary>Where the palms rest on the dragged mesh; empty when no surface was found.</summary>
        internal Vector3[]? Palms { get; set; }
    }
}
