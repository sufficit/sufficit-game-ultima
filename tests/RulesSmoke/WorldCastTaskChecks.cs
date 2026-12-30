using System.Text.Json;
using Ultima.Terrain;

// What a character is doing is read with no scene, page or graphics card.
internal static class WorldCastTaskChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldCastTask Read(string json)
        {
            using var document = JsonDocument.Parse(json);
            return WorldCastTask.Read(document.RootElement);
        }

        var start = new DateTimeOffset(2026, 12, 25, 11, 48, 0, TimeSpan.Zero);
        var working = Read("""{"state":" working ","task":{"title":" Budget ","since":"2026-12-25T11:48:00Z"}}""");
        check("a character's task has its state, title and start", working == new WorldCastTask("working", "Budget", start));
        check("a character without a state or task is idle", Read("{}") == new WorldCastTask("idle", "", null));
        check("a task that is not an object is no task", Read("""{"state":"waiting","task":"Budget"}""") == new WorldCastTask("waiting", "", null));
        check("a long state and title are cut to the label",
            Read($$$"""{"state":"{{{new string('s', 20)}}}","task":{"title":"{{{new string('t', 50)}}}"}}""") is { State.Length: 16, Title.Length: 40 });
        check("the caption changes with the state and with the title", working.Caption == "working|Budget" &&
            (working with { State = "failed" }).Caption != working.Caption && (working with { Title = "" }).Caption != working.Caption);
        check("the desk line shows the title, the age or both", WorldCastTask.Line("Budget", -1) == "Budget" &&
            WorldCastTask.Line("", 12) == "12 min" && WorldCastTask.Line("Budget", 120) == "Budget - 2 h" && WorldCastTask.Line("", -1) == "");
        string[] states = ["working", "waiting", "queued", "failed", "paused", "idle"];
        check("each state of a task has a colour of its own", states.Select(WorldCastTask.Tone).Distinct().Count() == states.Length);
        check("a character who is away looks paused", WorldCastTask.Tone("away") == WorldCastTask.Tone("paused"));
        check("an unknown state looks idle", WorldCastTask.Tone("dancing") == WorldCastTask.Tone("idle"));
    }
}
