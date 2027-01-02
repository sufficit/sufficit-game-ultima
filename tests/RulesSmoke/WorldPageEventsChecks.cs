using System.Text.Json;
using Ultima.Terrain;

internal static class WorldPageEventsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var events = new WorldPageEvents();
        check("A page with nothing to read gets no text", events.Drain() == "");

        events.Gamepad();
        events.Interact();
        events.Close();
        events.CameraView(2, false);
        events.CameraView(1, true);
        check("The page reads the events in the order they happened", events.Drain() ==
            "[{\"inputMode\":\"gamepad\"},{\"interact\":true},{\"close\":true}," +
            "{\"cameraView\":{\"view\":2,\"capture\":false}},{\"cameraView\":{\"view\":1,\"capture\":true}}]");
        check("An event is read once", events.Drain() == "");

        const string text = "Solte \"a pedra\"\nantes";
        events.Notice(text);
        using (var notice = JsonDocument.Parse(events.Drain()))
            check("A notice keeps its quotes and line breaks", notice.RootElement[0].GetProperty("status").GetString() == text);

        events.Marker("hit", "dig", WorldCollectTarget.None);
        events.Add("{\"moved\":1}");
        using var mixed = JsonDocument.Parse(events.Drain());
        check("Markers are counted and travel with the other events", events.Markers == 1 && mixed.RootElement.GetArrayLength() == 2
            && mixed.RootElement[0].GetProperty("marker").GetProperty("name").GetString() == "hit");
    }
}
