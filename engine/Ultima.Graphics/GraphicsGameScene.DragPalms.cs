using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The palms resting on a dragged object, the port of game-palm-contact.js: the engine (WorldPalmContact) finds the
    // surface points, the forward brace and the arm angles; GraphicsPlayerPalms aims the drawn bones at its answers.
    private readonly GraphicsPlayerPalms _palmRest = new();

    // The surface points under the palms, in the load's own space, chosen once when the grip begins; empty without a mesh.
    private double[] BindPalms(GraphicsCharacterRig rig, PlayerHeld<GraphicsScatterSet> held, PlayerDrag drag)
    {
        var copies = held.Item.Set.Current;
        if (Scene.Nodes.FirstOrDefault(node => ReferenceEquals(node.Instances, copies))?.Mesh is not { } mesh ||
            WorldLoadSurface.Of(mesh.Primitives.Select(primitive => (primitive.Positions, primitive.Indices))) is not { } surface) return [];
        var query = drag.PalmQuery(GraphicsPlayerPalms.Mirror(ShoulderOf(rig, 0)), GraphicsPlayerPalms.Mirror(ShoulderOf(rig, 1)),
            held.Contact, held.Item.Place);
        return _playerSession.BindPalms(surface.Vertices, surface.Indices, query);
    }

    // After the drawn body took its pose.
    private void RestPalms(GraphicsCharacterRig rig, PlayerHeld<GraphicsScatterSet> held, PlayerDrag drag)
    {
        if (!drag.PalmsSought) drag.RestPalms(BindPalms(rig, held, drag));
        if (!drag.PalmsRest) return;
        var place = held.Item.Place;
        _palmRest.Rest(_playerSession, rig, _playerAvatar?.Arms, GraphicsPlayerPalms.Mirror(drag.PalmAt(0, place)),
            GraphicsPlayerPalms.Mirror(drag.PalmAt(1, place)), _sim.Yaw);
    }
}
