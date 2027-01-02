using Ultima.Terrain;

// The bodies of the other players, kept by the engine for any view.
internal static class WorldRemoteLayerChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession session = new();
        session.Configure(PlayerSession.DefaultBody, ground.Surface);
        var joined = new List<string>();
        var dropped = new List<string>();
        var drawn = 0;
        var layer = new WorldRemoteLayer<string>(session,
            (id, _) =>
            {
                drawn++;
                return "body-" + id;
            },
            (serial, name) => joined.Add($"{serial}/{name}"),
            (serial, body) => dropped.Add($"{serial}/{body}"));

        layer.Apply([new("add", "a", "Ana", double.NaN, double.NaN, double.NaN), new("pose", "b", null, 20, 20, 0)], ground);
        check("Those who join are drawn once and named, also when a pose comes first",
            drawn == 2 && layer.Count == 2 && joined.SequenceEqual(["0/Ana", "1/"]));
        check("A body is found by serial and by id",
            layer[0] == "body-a" && layer.Find(1) == "body-b" && layer.Find("b") == "body-b");
        check("Someone who is not here has no body", layer.Find(9) is null && layer.Find("nobody") is null);
        check("Joining again draws nothing and gives the same serial",
            layer.Join("b", "Bia", ground) == 1 && drawn == 2 && joined.Count == 2);

        layer.Redraw((id, body) => $"{body}+{id}");
        check("A new model takes the place of every body",
            layer.All.Select(remote => remote.Drawn).Order().SequenceEqual(["body-a+a", "body-b+b"]) && layer.Find("a") == "body-a+a");

        layer.Apply([new("remove", "a", null, double.NaN, double.NaN, double.NaN), new("remove", "a", null, double.NaN, double.NaN, double.NaN)], ground);
        check("Who leaves is removed once, and the others stay",
            dropped.SequenceEqual(["0/body-a+a"]) && layer.Count == 1 && layer.Find("a") is null && layer.Find("b") == "body-b+b");
        check("Who comes back is drawn again under a new serial", layer.Join("a", "Ana", ground) == 2 && drawn == 3 && layer[2] == "body-a");
    }
}
