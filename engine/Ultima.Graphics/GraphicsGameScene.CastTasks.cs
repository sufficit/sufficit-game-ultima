using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine keeps the task lines and says when to draw one and where it stands (WorldCastTaskLayer).
    private WorldCastTaskLayer<Node>? _castTaskLayer;
    private WorldCastTaskLayer<Node> CastTasks => _castTaskLayer ??= new(
        (text, tone) => Scene.Add(Label(text.PadRight(1), tall: .16f, stateTone: tone)),
        serial => _remoteNodes[serial].Translation,
        serial => _castMembers.TryGetValue(serial, out var member) ? member.Pose.Drop : 0,
        PlaceLabel, line => Scene.Nodes.Remove(line));

    private void PlaceCastTasks()
    {
        if (_renderer is not null) CastTasks.Place(_renderer.Camera.Position, DateTimeOffset.UtcNow);
    }
}
