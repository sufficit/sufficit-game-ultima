using System.Numerics;
using System.Text.Json;
using Ultima.Terrain;

// The characters of a scene and their conversations are read with no scene, page or graphics card.
internal static class WorldCastRosterChecks
{
    internal static void Run(Action<string, bool> check)
    {
        using var document = JsonDocument.Parse("""
            {"characters":[
              {"id":"ana","name":"  Ana  ","station":"visitor","state":"idle","spot":2,"desk":300},
              7, {"name":"no id"}, {"id":""}, {"id":"ana","name":"again"},
              {"id":"rui","name":"abcdefghijklmnopqrstuvwxyz0123","desk":1,"spot":-4}],
             "exchanges":[
              {"from":"ana","to":"rui","title":" Budget "}, {"from":"ana","to":"ana"},
              {"from":"ana","to":"gone"}, "x", {"from":"rui","to":"ana"}]}
            """);
        var roster = WorldCastRoster.Read(document.RootElement);
        check("a scene lists each character with an id once, in the order of the data",
            string.Join(',', roster.Characters.Select(character => character.Id)) == "ana,rui" && roster.Contains("rui") && !roster.Contains("gone"));
        check("a character's name is trimmed and cut to the label",
            roster.Characters[0].Name == "Ana" && roster.Characters[1].Name == "abcdefghijklmnopqrstuvwxyz01");
        check("a spot or desk out of range counts as not given", roster.Places() is [var ana, var rui] &&
            ana == new WorldCastEntry("visitor", "idle", 2, -1) && rui == new WorldCastEntry(null, null, -1, 1));
        check("only conversations between two different characters of the scene are kept",
            roster.Exchanges.SequenceEqual([new WorldCastExchange(0, 1, "Budget"), new WorldCastExchange(1, 0, "")]));
        check("the title of a conversation shows near either character", WorldCastExchange.Readable(2, 0, 0, 0, 20, 0) &&
            WorldCastExchange.Readable(18, 0, 0, 0, 20, 0));
        check("the line of a conversation runs 1.1 m above the feet and its title stands at 2.25 m, over the names",
            WorldCastExchange.LineHeight == 1.1f && WorldCastExchange.TitleHeight == 2.25f &&
            WorldCastExchange.TitleHeight > WorldLabelHeight.Name(0));
        check("the title of a conversation is small, short and marked in teal",
            WorldCastExchange.TitleTall == .16f && WorldCastExchange.TitleLetters == 32 && WorldCastExchange.TitleTone == 0x6bc2bf);
        check("the line of a conversation is teal and lets a little through",
            WorldCastExchange.LineColour is { X: .15f, Y: .54f, Z: .52f, W: .85f });
        check("the title of a conversation hides far from both characters, even halfway", !WorldCastExchange.Readable(10, 0, 0, 0, 20, 0));
        check("the title of a conversation hides at exactly the reading distance",
            !WorldCastExchange.Readable(0, WorldCastExchange.ReadingDistance, 0, 0, 20, 0));
        check("the line of a conversation goes from one character to the other, above the feet of both",
            WorldCastExchange.Line(new(1, 2, 3), new(1, 2, 7)) is var (start, direction, length) &&
            start == new Vector3(1, 2 + WorldCastExchange.LineHeight, 3) && direction == Vector3.UnitZ && length == 4);
        check("two characters on the same place have no line between them", WorldCastExchange.Line(Vector3.One, Vector3.One) is null);
        check("the title of a conversation stands above the middle of the two, also on a slope",
            WorldCastExchange.TitlePlace(new(0, 0, 0), new(4, 2, -6)) == new Vector3(2, 1 + WorldCastExchange.TitleHeight, -3));
        check("characters that talk walk to each other", roster.Pairs().SequenceEqual([0, 1, 1, 0]));

        using var assigned = JsonDocument.Parse("""
            {"characters":[{"id":"a","spot":0},{"id":"b","spot":1}],"exchanges":[{"from":"a","to":"b"}]}
            """);
        var placed = WorldCastRoster.Read(assigned.RootElement);
        check("nobody walks to a conversation when the data gives every character a spot",
            placed.Exchanges.Count == 1 && placed.Pairs().Length == 0);

        using var crowd = JsonDocument.Parse("{\"characters\":[" +
            string.Join(',', Enumerable.Range(0, 60).Select(i => $"{{\"id\":\"c{i}\"}}")) + "]}");
        check("a crowded scene stops at the limit of characters",
            WorldCastRoster.Read(crowd.RootElement).Characters.Count == WorldCastRoster.MaxCharacters);
        using var list = JsonDocument.Parse("[]");
        check("data that is not a scene has nobody", WorldCastRoster.Read(list.RootElement) is { Characters.Count: 0, Exchanges.Count: 0 });
        using var emoji = JsonDocument.Parse("{\"title\":\"abc\\ud83d\\ude00\"}");
        check("a cut text never keeps half a symbol", WorldCastRoster.Line(emoji.RootElement, "title", 4) == "abc");
    }
}
