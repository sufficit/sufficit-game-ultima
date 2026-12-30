using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private void DrawCastTask(CastMember member)
    {
        RemoveCastTask(member);
        var text = WorldCastTask.Line(WorldLabelFont.Plain(member.Task, 32).Trim(), member.Age);
        member.Line = Scene.Add(Label(text.PadRight(1), tall: .16f, stateTone: WorldCastTask.Tone(member.State)));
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
            var age = WorldCastAge.Shown(WorldCastAge.Minutes(member.Since, now));
            if (member.Line is null || age != member.Age)
            {
                member.Age = age;
                DrawCastTask(member);
            }
            var position = (member.Desk ?? body.Translation) + new Vector3(0, WorldLabelHeight.Task(member.Pose.Drop), 0);
            member.Line!.Translation = position;
            member.Line.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, WorldLabelTurn.Yaw(eye.X, eye.Z, position.X, position.Z));
        }
    }
}
