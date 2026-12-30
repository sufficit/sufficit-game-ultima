using Ultima.Terrain;

// What the world already gave is applied to the ground with no scene, page or graphics card.
internal static class WorldCollectedChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround(authored: true);
        ground.ReplaceEdits("""[{"kind":"paint","x":4,"z":5,"r":3,"mat":"water","rev":7}]""");
        var collected = new HashSet<string>(StringComparer.Ordinal);

        check("Collected resources that are not a list change nothing",
            WorldCollected.Apply("{}", ground, collected) is null && collected.Count == 0);
        check("A collected object is remembered and leaves the ground alone",
            WorldCollected.Apply("""[{"id":"log:0","kind":"object"}]""", ground, collected) is { Length: 0 } &&
            collected.SetEquals(["log:0"]));
        check("Collected water asks for its ground to be painted again, without a new shape",
            WorldCollected.Apply("""[{"id":"water:7","kind":"object"}]""", ground, collected) is { } water &&
            water.SequenceEqual([4, 5, 3, 0]) && collected.Contains("water:7"));

        var before = ground.Surface.Height(20, 20);
        check("Collected soil leaves a pit",
            WorldCollected.Apply("""[{"id":"soil:1","kind":"soil","x":20,"z":20}]""", ground, collected) is { } soil &&
            soil.SequenceEqual([20, 20, WorldCollected.SoilRadius, 1]) && ground.Surface.Height(20, 20) < before);
        var dug = ground.Surface.Height(20, 20);
        check("A resource that was already collected does not dig again",
            WorldCollected.Apply("""[{"id":"soil:1","kind":"soil","x":20,"z":20}]""", ground, collected) is { Length: 0 } &&
            ground.Surface.Height(20, 20) == dug);
        check("Soil without a place digs nothing",
            WorldCollected.Apply("""[{"kind":"soil","z":20}]""", ground, collected) is { Length: 0 } &&
            ground.Surface.Height(20, 20) == dug);
    }
}
