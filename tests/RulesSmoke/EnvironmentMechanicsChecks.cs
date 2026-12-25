using System.Text.Json;
using Ultima.Environments;
using Ultima.Models.Characters;
using Ultima.Models.Core;
using Ultima.Terrain;

/// <summary>Each environment of the published catalog names its own mechanics.</summary>
internal static class EnvironmentMechanicsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var json = File.ReadAllText(Path.Combine(root, "src", "wwwroot", "environments.json"));
        var catalog = JsonSerializer.Deserialize(json, EnvironmentJson.Default.EnvironmentCatalog)!;
        EnvironmentDefinition Find(string id) => catalog.Environments.Single(environment => environment.Id == id);

        check("The published garden and office state the mechanics they had before the catalog named them",
            Find("garden").Mechanics == WorldGardenContent.Create().Mechanics &&
            Find("office").Mechanics == WorldRoomContent.Create().Mechanics);

        var stated = Find("office") with { Mechanics = new(Carry: true, Guide: false, Companion: true) };
        check("The mechanics an environment states survive the way to the scene",
            JsonSerializer.Deserialize(stated.MechanicsJson(), EnvironmentJson.Default.WorldMechanics) == stated.Mechanics);
        check("A mechanic left out is off, and an environment without mechanics sends nothing",
            JsonSerializer.Deserialize("{\"carry\":true}", EnvironmentJson.Default.WorldMechanics) == new WorldMechanics(true, false, false) &&
            (stated with { Mechanics = null }).MechanicsJson().Length == 0);

        var cast = WorldGardenContent.Create().Cast;
        var garden = Find("garden");
        check("The published garden keeps the guide and the companion where they stood", garden.Terrain!.Place(cast) == cast);
        var moved = garden with { Terrain = garden.Terrain with { Guide = new(12, -3), Wanderer = new(-8, 20) } };
        check("The places an environment states survive the way to the scene",
            JsonSerializer.Deserialize(moved.TerrainJson(), EnvironmentJson.Default.TerrainSettings)!.Place(cast) ==
            cast with { GuideX = 12, GuideZ = -3, CompanionHomeX = -8, CompanionHomeZ = 20 });
        check("An authored scene sends no terrain", Find("office").TerrainJson().Length == 0);

        var kind = WorldGardenContent.Create();
        check("The published garden and office change no rule or item",
            garden.ContentJson().Length == 0 && Find("office").ContentJson().Length == 0);
        const string changes = """
            {"rules":{"talkRadius":5,"tooFar":"Chegue mais perto."},
             "items":[{"id":"prop.stump","name":"Banco","blocking":"Never"},{"id":"office.box","carryKind":1}]}
            """;
        var changed = garden with { Content = JsonSerializer.Deserialize(changes, EnvironmentJson.Default.ContentSettings) };
        var content = JsonSerializer.Deserialize(changed.ContentJson(), EnvironmentJson.Default.ContentSettings)!.Apply(kind);
        check("An environment changes only the rules it names",
            changed.IsValid() && content.Rules == kind.Rules with { TalkRadius = 5, TooFar = "Chegue mais perto." });
        check("An environment changes only the item fields it names, and may add an item",
            content.Items.Find("prop.stump") == kind.Items.Find("prop.stump")! with { Name = "Banco", Blocking = WorldItemBlocking.Never } &&
            content.Items.Find("office.box") == new WorldItem("office.box") { CarryKind = 1 } &&
            content.Items.Find("prop.log") == kind.Items.Find("prop.log"));
        check("Changing one environment leaves the garden's content alone",
            kind.Items.Find("prop.stump")!.Name == "Toco" && kind.Items.Find("office.box") is null && kind.Rules.TalkRadius == 3.2);
        check("Invalid or repeated changes are refused",
            !(garden with { Content = new(new(TalkRadius: -1)) }).IsValid() &&
            !(garden with { Content = new(Items: [new("prop.log", Size: 0)]) }).IsValid() &&
            !(garden with { Content = new(Items: [new("prop.log"), new("prop.log")]) }).IsValid());

        var dressed = Find("office") with { Content = new(Models: new(Player: "character.wanderer", Guide: "character.wanderer")) };
        var bodies = JsonSerializer.Deserialize(dressed.ContentJson(), EnvironmentJson.Default.ContentSettings)!.Apply(kind);
        check("An environment changes only the character models it names",
            dressed.IsValid() && bodies.Cast == cast with { PlayerModel = "character.wanderer", GuideModel = "character.wanderer" } &&
            bodies.Rules == kind.Rules && content.Cast == cast);
        check("A character model that is not an id is refused",
            !(garden with { Content = new(Models: new(Guide: "")) }).IsValid() &&
            !(garden with { Content = new(Models: new(Player: "../villager")) }).IsValid());
        static bool Robed(ModelBase model) => model.Build(ModelParams.Default).Groups.Any(group => group.Id == "robe");
        check("Only the Guardian's model is a robe without legs", Robed(new Guardian()) && !Robed(new Villager()) && !Robed(new Wanderer()));
    }
}
