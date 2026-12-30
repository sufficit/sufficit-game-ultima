using Ultima.Terrain;

// Who stands in the load test's crowd is decided with no scene, page or graphics card.
internal static class WorldCrowdStandChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A crowd has the walkers asked for, up to the limit",
            WorldCrowdStand.Count("12") == 12 && WorldCrowdStand.Count("0") == 0 && WorldCrowdStand.Count("9999") == WorldCrowdStand.Limit);
        check("A crowd refuses what is not a plain number",
            WorldCrowdStand.Count("") is null && WorldCrowdStand.Count("-3") is null && WorldCrowdStand.Count("1.5") is null);

        bool shares = true, slots = true, phases = true;
        for (var count = 0; count <= WorldCrowdStand.Limit; count++)
        {
            var next = new int[WorldCrowdStand.Models.Length];
            for (var index = 0; index < count; index++)
            {
                var stand = WorldCrowdStand.At(index);
                slots &= stand.Slot == next[stand.Kind]++;
                phases &= stand.Phase is >= 0 and < 1;
            }
            for (var kind = 0; kind < next.Length; kind++) shares &= WorldCrowdStand.Share(count, kind) == next[kind];
        }
        check("Each model gets exactly the walkers that wear it", shares);
        check("The walkers of a model are numbered without gaps", slots);
        check("Every walk starts inside the clip", phases);
        var (one, other) = (WorldCrowdStand.At(0), WorldCrowdStand.At(2));
        check("Two walkers of one model differ in turn and step", one.Kind == other.Kind && one.Turn != other.Turn && one.Phase != other.Phase);
    }
}
