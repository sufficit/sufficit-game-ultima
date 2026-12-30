using Ultima.Terrain;

// What the player's body follows in a frame, gathered without a view.
internal static class PlayerBodyStepChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var player = new PlayerSession();
        var talk = new WorldTalk();
        var companion = new WorldCompanion();
        PlayerBodyStep Read() => player.BodyStep(.1, .2, .3, .4, 6, talk, companion);

        var idle = Read();
        check("The body keeps the gait its view hands over",
            idle.Phase == .1 && idle.Weight == .2 && idle.Clock == .3 && idle.Speech == .4 && idle.NameLength == 6);
        check("Without a conversation or an action the body follows no point",
            double.IsNaN(idle.PartnerX) && double.IsNaN(idle.PartnerZ) && double.IsNaN(idle.ActionX) && double.IsNaN(idle.ActionZ) &&
            idle.ActionDuration == 0 && idle.ActionBend == 0 && idle.ActionReach == 0);

        talk.Open(true, WorldCast.Current.CompanionSpeaker);
        var beside = Read();
        check("In a conversation with the companion the body follows the companion",
            beside.PartnerX == companion.X && beside.PartnerZ == companion.Z);
        talk.Open(true, "guide");
        var guided = Read();
        check("In a conversation with the guide the body follows the guide",
            guided.PartnerX == WorldGuide.X && guided.PartnerZ == WorldGuide.Z);
        talk.Open(false, null);
        check("The body lets go of the partner when the conversation closes", double.IsNaN(Read().PartnerX));

        var dig = player.BeginAction("dig", null, false)!;
        player.Action.Begin(dig, 3, -2);
        player.Action.Advance(.2, 0, .4);
        var digging = Read();
        check("While digging the body follows the point, the time and the measurements of the action",
            digging.ActionX == 3 && digging.ActionZ == -2 && digging.ActionElapsed == player.Action.Elapsed && digging.ActionElapsed > 0 &&
            digging.ActionDuration == dig.Duration && digging.ActionBend == dig.Bend && digging.ActionReach == dig.Reach);
    }
}
