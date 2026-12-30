using Ultima.Terrain;

// Other players joining, moving and leaving without a view.
internal static class PlayerRemotesChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        var updates = WorldRemoteUpdate.Read("""
            [{"op":"add","id":"a","name":"Ana"},{"op":"pose","id":"b","x":1.5,"z":-2,"yaw":0.5},{"op":"pose","id":"b","x":"far"},
             {"op":"add"},{"op":"dance","id":"c"},{"id":"d"},{"op":"remove","id":"a"}]
            """);
        check("Updates keep their order and those without id or with an unknown op are left out",
            updates.Select(update => update.Op + update.Id).SequenceEqual(["adda", "poseb", "poseb", "removea"]));
        check("An update carries its name and pose, and a missing number is not a number",
            updates[0].Name == "Ana" && updates[1] is { X: 1.5, Z: -2, Yaw: .5 } &&
            double.IsNaN(updates[2].X) && double.IsNaN(updates[2].Yaw));

        PlayerSession session = new();
        session.Configure(PlayerSession.DefaultBody, ground.Surface);
        var first = session.JoinRemote("a", "Ana", ground);
        var (x, z) = WorldRemoteSpawn.Slot(0);
        check("A player who joins waits on the ground at the first place",
            first == (0, x, ground.Surface.Height(x, z) + PlayerSimulation.StandGap, z));
        check("A player already here does not join again",
            session.JoinRemote("a", "Ana", ground) is null && session.JoinRemote("b", null, ground) is { Serial: 1 });
        check("Only a player who is here leaves", session.LeaveRemote("a") && !session.LeaveRemote("a"));
        check("A player who comes back gets a new serial", session.JoinRemote("a", "Ana", ground) is { Serial: 2 });

        session.LeaveRemote("a");
        session.MoveRemote(new("pose", "b", null, 20, 20, double.NaN));
        var frame = session.RemoteAvatars!.Tick(1 / 60d, 0, 0);
        check("The first pose places the player there, with yaw 0 when it has no direction",
            frame.Length == PlayerRemoteAvatars.Stride && frame[0] == 1 &&
            Math.Abs(frame[1] - 20) < 1e-6 && Math.Abs(frame[3] - 20) < 1e-6 && frame[4] == 0);
        session.MoveRemote(new("pose", "b", null, double.NaN, 5, 1));
        session.MoveRemote(new("pose", "nobody", null, 5, 5, 1));
        frame = session.RemoteAvatars.Tick(1 / 60d, 0, 0);
        check("A pose without a position, or of someone who is not here, moves nobody",
            frame.Length == PlayerRemoteAvatars.Stride && Math.Abs(frame[1] - 20) < 1e-6 && Math.Abs(frame[3] - 20) < 1e-6);

        session.ResetRemotes();
        check("A new scene starts without the other players, and they can join again",
            session.RemoteAvatars.Tick(1 / 60d, 0, 0).Length == 0 && session.JoinRemote("b", null, ground) is { Serial: 0 });
    }
}
