using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const float CastTaskGap = .19f;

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
            var position = (member.Desk ?? body.Translation) + new Vector3(0, (float)LabelHeight - CastTaskGap - member.Pose.Drop, 0);
            member.Line!.Translation = position;
            member.Line.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(eye.X - position.X, eye.Z - position.Z));
        }
    }
}
