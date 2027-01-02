using Ultima.Terrain;

// The engine keeps the conversations drawn between characters with no scene, page or graphics card.
internal static class WorldCastLinkLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var log = new List<string>();
        var lines = 0;
        var layer = new WorldCastLinkLayer<string>(() =>
        {
            log.Add("line");
            return "line " + ++lines;
        }, text =>
        {
            log.Add("title " + text);
            return "plate " + text;
        }, drawn => log.Add("drop " + drawn));

        layer.Sync(new Dictionary<(int From, int To), string> { [(1, 2)] = " Orçamento ", [(2, 1)] = "" });
        check("Each open conversation gets a line, and a plate only when it has a title",
            log.SequenceEqual(["line", "title Orcamento", "line"]) && layer.Drawn[(2, 1)].Title is null);

        log.Clear();
        layer.Sync(new Dictionary<(int From, int To), string> { [(1, 2)] = "Orçamento", [(2, 1)] = "" });
        check("A conversation that did not change is not drawn again", log.Count == 0 && layer.Drawn.Count == 2);

        layer.Sync(new Dictionary<(int From, int To), string> { [(1, 2)] = "Prazo", [(2, 1)] = "" });
        check("A new title replaces the plate and keeps the line",
            log.SequenceEqual(["drop plate Orcamento", "title Prazo"]) && layer.Drawn[(1, 2)].Line == "line 1");

        log.Clear();
        layer.Sync(new Dictionary<(int From, int To), string> { [(1, 2)] = "", [(2, 1)] = "" });
        check("A title that was cleared loses only its plate",
            log.SequenceEqual(["drop plate Prazo"]) && layer.Drawn[(1, 2)] == ("line 1", null, ""));

        layer.Sync(new Dictionary<(int From, int To), string> { [(2, 1)] = "Fim" });
        log.Clear();
        layer.Sync(new Dictionary<(int From, int To), string>());
        check("A closed conversation loses its line and its title",
            log.SequenceEqual(["drop line 2", "drop plate Fim"]) && layer.Drawn.Count == 0);
    }
}
