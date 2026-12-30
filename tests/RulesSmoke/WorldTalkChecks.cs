using Ultima.Terrain;

// The conversation partner and the guide's heading, with no scene, page or graphics card.
internal static class WorldTalkChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var cast = WorldCast.Current;
        var talk = new WorldTalk();
        var companion = new WorldCompanion();
        check("Nobody is the partner before a conversation", talk.Partner is null && double.IsNaN(talk.Place(companion).X));
        talk.Open(true, cast.CompanionSpeaker);
        check("The companion's name makes it the partner",
            talk.Partner == WorldTalk.Companion && talk.Place(companion) == (companion.X, companion.Z));
        talk.Open(true, "someone else");
        check("Any other speaker is the guide",
            talk.Partner == WorldTalk.Guide && talk.Place(companion) == (cast.GuideX, cast.GuideZ));
        check("A line moves the mouth of the player or of the partner",
            talk.Voice(cast.PlayerSpeaker) == WorldTalk.Player && talk.Voice("someone else") == WorldTalk.Guide);
        talk.Open(true, null);
        check("A window without a speaker has no partner", talk.Partner is null);
        talk.Open(false, cast.CompanionSpeaker);
        check("Closing the conversation leaves no partner", talk.Partner is null && talk.Voice("someone else") is null);
        check("The mouth moves for a bounded time", WorldTalk.Seconds(0) == .65 && WorldTalk.Seconds(1000) == 3.2 &&
            Math.Abs(WorldTalk.Seconds(50) - 1.9) < 1e-9);

        var ground = new WorldGround(authored: true);
        var session = new PlayerSession();
        var guide = new WorldGuide();
        check("The guide's ring lies just above the ground at its place",
            Math.Abs(WorldGuide.RingHeight(ground) - ground.Surface.Height(cast.GuideX, cast.GuideZ) - .06) < 1e-9);
        check("The guide's ring is wide, thin and round",
            WorldGuide.RingDiameter == 1.5f && WorldGuide.RingThickness == .08f && WorldGuide.RingSides == 32);
        check("The guide's ring shines gold", WorldGuide.RingGlow is { X: .95f, Y: .75f, Z: .2f });
        void Frame(bool listening) =>
            guide.Advance(session, ground, listening, cast.GuideX + 2, cast.GuideZ, 0, 0, 0, 0, .05, 3);
        Frame(false);
        check("The guide keeps its heading while nobody talks to it", guide.Yaw == 0);
        for (var i = 0; i < 200; i++) Frame(true);
        check("The guide turns to the player who talks to it", Math.Abs(Math.IEEERemainder(guide.Yaw - Math.PI / 2, Math.Tau)) < .01);
        var yaw = guide.Yaw;
        Frame(false);
        check("The guide keeps its heading after the talk", guide.Yaw == yaw);
    }
}
