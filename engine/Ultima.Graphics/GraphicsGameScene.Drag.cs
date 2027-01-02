using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Pushing and pulling an object too heavy to lift, the port of game-carry.js moveDrag: the engine
    // decides grip, speed, slope and impact (WorldDrag) and keeps the object's state (PlayerDrag); the scene shows it.

    // The solids around the held object, which the engine checks before moving it; nothing to check at rest.
    private ReadOnlySpan<double> SolidsAroundDrag()
    {
        if (_held is not { Drag: { } drag, Item: var item }) return [];
        drag.Follow(item);
        return _sim.Moving ? SolidBounds(drag.X, drag.Z, drag.Reach, drag.Reach) : [];
    }

    // Shows what the engine's step did to the held object.
    private void ShowDrag()
    {
        if (_held is not { Drag: { } drag, Item: var item }) return;
        if (drag.Released)
        {
            ReleaseDrag();
            return;
        }
        if (drag.Lead(item)) RootEarth.Follow(item);
    }

    // A click on the held object moves the grip towards that point.
    private void AimDrag(PlayerHeld<GraphicsScatterSet> held, Ray ray)
    {
        var target = PickGarden(ray);
        if (held.Drag is not { } drag || target is not { } hit || ScatterOf(hit.Node) != held.Item.Set || hit.Instance != held.Item.Index) return;
        _playerSession.AimGrip(drag, held.Item, hit.Point);
    }

    private void ReleaseDrag()
    {
        if (_held is not { Drag: { } drag } held) return;
        var item = held.Item;
        if (_garden.Scatters.Release(item, drag)) ShareRelocation(item, drag.X, drag.Y, drag.Z, drag.Yaw);
        RootEarth.Follow(item);
        EndCarry();
        CutScenery();
        Notice(WorldCarryNotices.Released);
    }
}
