using System.Text.Json;
using Ultima.Terrain;

// What the page is told about a collection, from the click to the hit, without a view.
internal static class PlayerCollectEventsChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession session = new();
        PlayerSimulation body = new() { X = 3, Z = 4, Feet = 10 };
        WorldPageEvents events = new();
        HashSet<string> collected = ["placed:taken"];
        WorldCollectPick stone = new("placed:stone", "material.water", null), taken = new("placed:taken", "material.water", null);
        var middle = 10 + PlayerCameraRig.BodyHeight / 2;

        session.Collect(body, ground, stone, 4, middle, 4, collected, false, false, events);
        check("An accepted click says nothing before the hit", session.Action.Active && events.Drain() == "");

        session.Collect(body, ground, taken, 4, middle, 4, collected, false, false, events);
        using (var refused = JsonDocument.Parse(events.Drain()))
            check("A refused click tells the player why",
                refused.RootElement[0].GetProperty("status").GetString() == WorldInteraction.AlreadyCollected);

        session.AdvanceAction(.1, 0, .2, events);
        check("Nothing is told before a marker is crossed", events.Drain() == "");
        session.AdvanceAction(.25, .2, .6, events);
        using (var hit = JsonDocument.Parse(events.Drain()))
        {
            var marker = hit.RootElement[0].GetProperty("marker");
            check("The hit names what the accepted click took", hit.RootElement.GetArrayLength() == 1 && marker.GetProperty("name").GetString() == "hit" &&
                marker.GetProperty("target").GetProperty("resource").GetProperty("id").GetString() == "placed:stone");
        }

        session.Collect(body, ground, default(WorldCollectPick), 4, middle, 5, collected, false, false, events);
        session.AdvanceAction(.3, 0, .55, events);
        using var dug = JsonDocument.Parse(events.Drain());
        check("The next accepted click replaces the target", dug.RootElement[0].GetProperty("marker").GetProperty("target")
            .GetProperty("resource").GetProperty("kind").GetString() == "soil");
    }
}
