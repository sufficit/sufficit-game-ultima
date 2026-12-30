using Ultima.Terrain;

// The action a player is playing, without a view.
internal static class PlayerActionRunChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession digger = new(), idle = new();
        var action = digger.Action;
        check("Without an action nothing plays and no point is reached for",
            !action.Active && action.Progress == -1 && double.IsNaN(action.X) && action.Advance(1, 0, 1).Length == 0 && action.Elapsed == 0);

        var dig = digger.BeginAction("dig", null, false)!;
        action.Begin(dig, 3, -2);
        check("An action starts at zero towards its point, for its player only",
            action.Active && action.Progress == 0 && action.X == 3 && action.Z == -2 && !idle.Action.Active);
        check("No marker is sent before its time", action.Advance(.2, 0, .4).Length == 0 && Math.Abs(action.Progress - .4) < 1e-9);
        check("The hit is sent once", action.Advance(.275, .4, .55) is [{ Name: "hit", Payload: "collect" }] &&
            action.Advance(.29, .55, .58).Length == 0);
        check("A frozen frame sends nothing and keeps the action", action.Advance(.29, .58, .58).Length == 0 && action.Active);

        action.Begin(dig, 5, 6);
        check("A new action replaces the one playing", action.Elapsed == 0 && action.X == 5 && action.Z == 6);
        check("One long frame sends every marker in order and ends the action",
            action.Advance(.6, 0, 1.2) is [{ Name: "hit" }, { Name: "sound" }] && !action.Active && action.Progress == -1 && double.IsNaN(action.Z));

        action.Begin(dig, 1, 1);
        digger.ConfigureProfile("null", ground.Surface);
        check("A new scene starts without the action of the previous one", !action.Active && double.IsNaN(action.X));
    }
}
