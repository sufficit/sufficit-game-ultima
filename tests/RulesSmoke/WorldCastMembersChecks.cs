using System.Text.Json;
using Ultima.Terrain;

// The engine applies the roster of an authored scene with no scene, page or graphics card.
internal static class WorldCastMembersChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var log = new List<string>();
        var serials = new Dictionary<string, int>();
        var desks = new Dictionary<int, (double X, double Y, double Z)?>();
        var actors = new Dictionary<int, WorldCastMember>();
        var next = 0;
        var members = new WorldCastMembers(key =>
        {
            if (!serials.TryGetValue(key, out var serial)) serials.Add(key, serial = next++);
            return serial;
        }, (serial, key) =>
        {
            serials.Remove(key);
            log.Add($"leave {serial} {key}");
        }, (serial, member) =>
        {
            actors[serial] = member;
            log.Add($"label {serial} {member.Label?.Title}");
        }, (serial, _, desk) => desks[serial] = desk);

        var ground = new WorldGround(authored: true);
        var places = new WorldCastPlaces([new(1, 2, 0, .4), new(5, 2, 0, .4)], [], [], null);
        WorldCastArrangement Arrange(string characters)
        {
            using var document = JsonDocument.Parse("{\"characters\":[" + characters + "]}");
            return members.Arrange(WorldCastRoster.Read(document.RootElement), places, ground);
        }

        const string Ana = "{\"id\":\"a\",\"name\":\"Ana\",\"state\":\"working\"}", Bia = "{\"id\":\"b\",\"name\":\"Bia\",\"state\":\"working\"}";
        var both = Arrange(Ana + "," + Bia);
        check("Each character of a roster joins once and gets its label", log.SequenceEqual(["label 0 Ana", "label 1 Bia"]));
        check("A roster gives each character its desk, in order",
            both.Serials.SequenceEqual([0, 1]) && both.Host == -1 && both.Seats[0].X == 1 && both.Seats[1].X == 5);
        check("A character without a task has no line over a desk", desks[0] is null && desks[1] is null);

        log.Clear();
        Arrange(Ana + "," + Bia);
        check("The same roster again draws no label", log.Count == 0);

        actors[1].Pose.Advance(5, 2, 0, 1 / 60d);
        check("A seated character is lowered, another player is not", members.Drop(1) > 0 && members.Drop(0) == 0 && members.Drop(99) == 0);

        var one = Arrange(Bia.Replace("Bia", "Beatriz", StringComparison.Ordinal));
        check("Who is not in the roster leaves, and a new name changes the label",
            log.SequenceEqual(["leave 0 cast:a", "label 1 Beatriz"]) && one.Serials.SequenceEqual([1]));

        log.Clear();
        var back = Arrange(Bia.Replace("Bia", "Beatriz", StringComparison.Ordinal) + "," + Ana);
        check("Who comes back is a new character", log.SequenceEqual(["label 2 Ana"]) && back.Serials.SequenceEqual([1, 2]) && members.Drop(2) == 0);
    }
}
