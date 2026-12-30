using System.Text.Json.Nodes;
using Ultima.Terrain;

// World operations change the map's list with no scene, page or graphics card.
internal static class WorldPlacementListChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var list = new WorldPlacementList();
        list.Read("""[{"uid":"a","asset":"tree","parameters":{"x":1,"y":2}},{"asset":"tree"},{"uid":"b","asset":"rock"}]""");
        check("The list keeps the map's placements that have a uid", Uids() == "a,b" && list.Count("tree") == 1 && list.Count("none") == 0);

        check("A placed object joins the list", Apply("""{"kind":"place","uid":"c","asset":"tree"}""") && Uids() == "a,b,c" && list.Count("tree") == 2);
        check("Placing the same uid again replaces it",
            Apply("""{"kind":"place","uid":"c","asset":"rock"}""") && Uids() == "a,b,c" && list.Count("tree") == 1 && list.Count("rock") == 2);
        check("Customizing changes only the parameters it names",
            Apply("""{"kind":"customize","uid":"a","parameters":{"y":5,"z":6}}""") &&
            Item(0)["parameters"]!.ToJsonString() == """{"x":1,"y":5,"z":6}""");
        check("Customizing gives parameters to an object that had none",
            Apply("""{"kind":"customize","uid":"b","parameters":{"z":7}}""") && Item(1)["parameters"]!.ToJsonString() == """{"z":7}""");
        check("An unknown object, a missing uid or another kind changes nothing",
            !Apply("""{"kind":"customize","uid":"lost","parameters":{"z":7}}""") && !Apply("""{"kind":"place","asset":"tree"}""") &&
            !Apply("""{"kind":"dig","uid":"a"}""") && Uids() == "a,b,c");
        check("A removed object leaves the list", Apply("""{"kind":"remove","uid":"a"}""") && Uids() == "b,c" && list.Count("tree") == 0);

        list.Read("""[{"uid":"d","asset":"tree"}]""");
        check("A new map replaces the whole list", Uids() == "d");

        bool Apply(string json) => list.Apply(JsonNode.Parse(json)!.AsObject());
        JsonNode Item(int index) => JsonNode.Parse(list.ToJson())!.AsArray()[index]!;
        string Uids() => string.Join(',', JsonNode.Parse(list.ToJson())!.AsArray().Select(item => (string?)item!["uid"]));
    }
}
