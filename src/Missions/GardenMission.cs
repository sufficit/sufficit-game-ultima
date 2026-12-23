using Ultima.Npc;

namespace Ultima.Missions;

/// <summary>
/// The first mission: accept the Guardian's request, gather garden objects, plant flowers and return for the reward.
/// Immutable; each step returns the same instance when it does not apply. The page saves it in the browser.
/// </summary>
public sealed record GardenMission(MissionStage Stage, int Gathered, bool Dismissed = false)
{
    public const int Required = 3;
    public const string FlowerAsset = "flora.flowers";
    public const string RewardId = "mission:first-garden-bed";
    public const string RewardItem = "Broche da Guardiã";
    public const string AcceptTopic = "mission.accept";
    public const string FinishTopic = "mission.finish";

    public static GardenMission Start { get; } = new(MissionStage.Offered, 0);

    /// <summary>A saved mission made consistent, or a new one when nothing valid was saved.</summary>
    public static GardenMission Restore(GardenMission? saved)
    {
        if (saved is null || !Enum.IsDefined(saved.Stage)) return Start;
        return saved.Stage switch
        {
            MissionStage.Offered => Start,
            MissionStage.Gathering when saved.Gathered >= Required => new(MissionStage.Planting, Required),
            MissionStage.Gathering => new(MissionStage.Gathering, Math.Max(0, saved.Gathered)),
            _ => saved with { Gathered = Required, Dismissed = saved.Dismissed && saved.Stage == MissionStage.Done }
        };
    }

    /// <summary>Applies a Guardian topic the player chose.</summary>
    public GardenMission Choose(string topic) => (Stage, topic) switch
    {
        (MissionStage.Offered, AcceptTopic) => new(MissionStage.Gathering, 0),
        (MissionStage.Returning, FinishTopic) => this with { Stage = MissionStage.Done },
        _ => this
    };

    /// <summary>Counts a newly collected resource; soil and water do not count.</summary>
    public GardenMission Collect(string kind)
    {
        if (Stage != MissionStage.Gathering || kind != "object") return this;
        return Gathered + 1 >= Required ? new(MissionStage.Planting, Required) : this with { Gathered = Gathered + 1 };
    }

    /// <summary>Records a placement the game server confirmed.</summary>
    public GardenMission Plant(string asset) =>
        Stage == MissionStage.Planting && asset == FlowerAsset ? this with { Stage = MissionStage.Returning } : this;

    public GardenMission Dismiss() => Stage == MissionStage.Done ? this with { Dismissed = true } : this;

    /// <summary>What the player can tell the Guardian now.</summary>
    public IReadOnlyList<DialogTopic> Topics() => Stage switch
    {
        MissionStage.Offered => [new(AcceptTopic, "Posso ajudar no jardim?",
            "Que bom! Quero um canteiro novo na clareira. Recolha 3 coisas espalhadas pelo jardim, como pedras, plantas ou cogumelos, e depois plante flores onde achar mais bonito.")],
        MissionStage.Returning => [new(FinishTopic, "Plantei as flores.",
            "Ficou lindo! O jardim lembra de quem cuida dele. Leve este broche: agora você faz parte da clareira.")],
        _ => []
    };

    public string Objective() => Stage switch
    {
        MissionStage.Offered => "Procure a Guardiã na clareira e ofereça ajuda.",
        MissionStage.Gathering => $"Recolha objetos do jardim: {Gathered} de {Required}.",
        MissionStage.Planting => "Plante flores em qualquer lugar da clareira.",
        MissionStage.Returning => "Volte e conte à Guardiã.",
        _ => $"Missão concluída! Você ganhou: {RewardItem}."
    };
}
