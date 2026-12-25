using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const float CastTaskGap = .19f;

    // The desk a task belongs to. Without a task, or for a visitor with no desk, the line follows the body instead.
    private static SceneSeat? CastDesk(SceneCastSettings layout, JsonElement entry, int index, int host, string task)
    {
        if (task.Length == 0) return null;
        if (index == host) return layout.Reception;
        var desk = CastIndex(entry, "desk");
        if (desk < 0 && Text(entry, "station") is null) desk = index;
        return desk >= 0 && desk < layout.Seats.Length ? layout.Seats[desk] : null;
    }

    private void DrawCastTask(CastMember member)
    {
        RemoveCastTask(member);
        var age = GraphicsCastAge.Text(member.Age);
        var text = GraphicsLabelFont.Plain(member.Task, 32).Trim();
        text = age.Length == 0 ? text : text.Length == 0 ? age : text + " - " + age;
        member.Line = Scene.Add(Label(text.PadRight(1), tall: .16f, stateTone: CastTone(member.State)));
    }

    private void RemoveCastTask(CastMember member)
    {
        if (member.Line is { } line) Scene.Nodes.Remove(line);
        member.Line = null;
    }

    // Each frame: a task stays over its desk while its owner walks away, and is redrawn when its age changes.
    private void PlaceCastTasks()
    {
        if (_renderer is null || _castMembers.Count == 0) return;
        var eye = _renderer.Camera.Position;
        var now = DateTimeOffset.UtcNow;
        foreach (var (serial, member) in _castMembers)
        {
            if (!_remoteNodes.TryGetValue(serial, out var body)) continue;
            var age = GraphicsCastAge.Shown(GraphicsCastAge.Minutes(member.Since, now));
            if (member.Line is null || age != member.Age)
            {
                member.Age = age;
                DrawCastTask(member);
            }
            var position = (member.Desk ?? body.Translation) + new Vector3(0, (float)LabelHeight - CastTaskGap - member.Drop, 0);
            member.Line!.Translation = position;
            member.Line.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(eye.X - position.X, eye.Z - position.Z));
        }
    }
}
