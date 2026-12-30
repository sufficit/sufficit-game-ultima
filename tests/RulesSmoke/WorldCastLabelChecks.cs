using System.Text.Json;
using Ultima.Terrain;

// What a character's label shows, and when it changes, is decided with no scene, page or graphics card.
internal static class WorldCastLabelChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldCastLabel Read(string name, string json)
        {
            using var document = JsonDocument.Parse(json);
            return WorldCastLabel.Read(name, WorldCastTask.Read(document.RootElement), document.RootElement);
        }
        static string Badge(string text) => "{\"profile\":{\"badge\":\"" + text + "\"}}";

        check("A label shows the name, or NPC without one", Read("Ana", "{}").Title == "Ana" && Read("", "{}").Title == "NPC");
        check("A label carries the portrait of the profile", Read("Ana", Badge("photo")).Badge == "photo");
        check("A profile or portrait of another kind is no portrait", Read("Ana", "{\"profile\":\"photo\"}").Badge is null &&
            Read("Ana", "{\"profile\":{\"badge\":7}}").Badge is null && Read("Ana", "{}").Badge is null);
        check("A portrait over the limit is ignored", Read("Ana", Badge(new string('a', WorldCastLabel.MaxBadge))).Badge is not null &&
            Read("Ana", Badge(new string('a', WorldCastLabel.MaxBadge + 1))).Badge is null);
        check("The same entry gives an equal label", Read("Ana", Badge("photo")) == Read("Ana", Badge("photo")));
        check("A new name, state or portrait changes the label", Read("Ana", "{}") != Read("Bia", "{}") &&
            Read("Ana", "{\"state\":\"working\"}") != Read("Ana", "{}") && Read("Ana", Badge("photo")) != Read("Ana", "{}"));
    }
}
