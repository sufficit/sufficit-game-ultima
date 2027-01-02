using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The task lines shown over the desks of scene characters. It keeps what the view drew for each one, draws it again when
/// the task or its shown age changes, and says where it stands each frame. Renderer axes.
/// </summary>
/// <param name="draw">Draws a line from its text and the colour (0xRRGGBB) of its state.</param>
/// <param name="feet">Where the body of a serial stands.</param>
/// <param name="lowered">How much the pose of a serial lowers its body, in metres.</param>
/// <param name="place">Puts a line at a place, turned about the up axis by an angle in radians.</param>
/// <param name="drop">Removes a line the view drew.</param>
internal sealed partial class WorldCastTaskLayer<T>(Func<string, uint, T> draw, Func<int, Vector3> feet, Func<int, float> lowered,
    Action<T, Vector3, float> place, Action<T> drop) where T : class
{
    private readonly Dictionary<int, Line> _lines = [];

    /// <summary>The shown age of a character's task (WorldCastAge.Shown); -1 when it has none.</summary>
    internal int Age(int serial) => _lines.TryGetValue(serial, out var line) ? line.Age : -1;

    /// <summary>Whether a character's line stays over a desk instead of following its body.</summary>
    internal bool AtDesk(int serial) => _lines.TryGetValue(serial, out var line) && line.Desk is not null;

    /// <summary>What a character is doing, and its desk if the line belongs to one. The line is drawn with the next frame.</summary>
    internal void Set(int serial, WorldCastTask task, Vector3? desk)
    {
        if (!_lines.TryGetValue(serial, out var line)) _lines.Add(serial, line = new Line());
        if (line.Task.Caption != task.Caption) Erase(line);
        (line.Task, line.Desk) = (task, desk);
    }

    /// <summary>The character left: its line goes too.</summary>
    internal void Remove(int serial)
    {
        if (_lines.Remove(serial, out var line)) Erase(line);
    }

    /// <summary>Each frame: a line stays over its desk while its owner walks away, and is redrawn when its age changes.</summary>
    internal void Place(Vector3 eye, DateTimeOffset now)
    {
        foreach (var (serial, line) in _lines)
        {
            var age = WorldCastAge.Shown(WorldCastAge.Minutes(line.Task.Since, now));
            if (line.Drawn is null || age != line.Age)
            {
                Erase(line);
                line.Age = age;
                line.Drawn = draw(WorldCastTask.Line(WorldLabelText.Task(line.Task.Title), age), WorldCastTask.Tone(line.Task.State));
            }
            var position = (line.Desk ?? feet(serial)) + new Vector3(0, WorldLabelHeight.Task(lowered(serial)), 0);
            place(line.Drawn, position, WorldLabelTurn.Yaw(eye.X, eye.Z, position.X, position.Z));
        }
    }

    private void Erase(Line line)
    {
        if (line.Drawn is { } drawn) drop(drawn);
        line.Drawn = null;
    }
}
