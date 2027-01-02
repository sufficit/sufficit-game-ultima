using System.Numerics;
using Ultima.Terrain;

// The engine keeps the task lines of scene characters with no scene, page or graphics card.
internal static class WorldCastTaskLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var log = new List<string>();
        var places = new Dictionary<string, Vector3>();
        var feet = new Dictionary<int, Vector3> { [1] = new(2, 0, 3), [2] = new(-4, 0, 0) };
        var layer = new WorldCastTaskLayer<string>((text, tone) =>
        {
            log.Add("draw " + text);
            return text + "#" + tone;
        }, serial => feet[serial], _ => 0, (line, position, _) => places[line] = position, line => log.Add("drop " + line));

        var now = new DateTimeOffset(2027, 1, 2, 12, 0, 0, TimeSpan.Zero);
        var budget = new WorldCastTask("working", "Budget", now.AddMinutes(-5));
        var green = "#" + WorldCastTask.Tone("working");
        string Text(string title, int age) => WorldCastTask.Line(WorldLabelText.Task(title), age);
        var five = Text("Budget", 5);
        var six = Text("Budget", 6);
        var height = new Vector3(0, WorldLabelHeight.Task(0), 0);

        layer.Set(1, budget, new Vector3(7, 0, 7));
        check("A task line waits for the next frame", log.Count == 0 && layer.AtDesk(1));
        layer.Place(Vector3.Zero, now);
        layer.Place(Vector3.Zero, now.AddSeconds(20));
        check("A task line is drawn once while nothing changes", log.SequenceEqual(["draw " + five]) && layer.Age(1) == 5);

        feet[1] = new(0, 0, 0);
        layer.Place(Vector3.Zero, now);
        check("A task line stays over its desk while its owner walks away", places[five + green] == new Vector3(7, 0, 7) + height);

        log.Clear();
        layer.Place(Vector3.Zero, now.AddMinutes(1));
        check("A task line is redrawn when its age changes", log.SequenceEqual(["drop " + five + green, "draw " + six]));

        log.Clear();
        layer.Set(1, budget, null);
        layer.Place(Vector3.Zero, now.AddMinutes(1));
        check("Without a desk the line follows the body, with no new drawing",
            log.Count == 0 && !layer.AtDesk(1) && places[six + green] == feet[1] + height);

        layer.Set(1, budget with { State = "waiting" }, null);
        check("A new state drops the former line", log.SequenceEqual(["drop " + six + green]));

        log.Clear();
        layer.Place(Vector3.Zero, now.AddMinutes(1));
        layer.Remove(1);
        layer.Remove(1);
        check("A character who leaves loses its line, once",
            log.SequenceEqual(["draw " + six, "drop " + six + "#" + WorldCastTask.Tone("waiting")]) && layer.Age(1) == -1);
    }
}
