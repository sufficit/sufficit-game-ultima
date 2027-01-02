using Ultima.Terrain;

// A collection click decided without a view.
internal static class PlayerCollectChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession session = new();
        PlayerSimulation body = new() { X = 3, Z = 4, Feet = 10 };
        var middle = 10 + PlayerCameraRig.BodyHeight / 2;
        check("Reach is 3.5 m around the middle of the body",
            PlayerSession.Reaches(body, ground, 6.4, middle, 4) && !PlayerSession.Reaches(body, ground, 6.6, middle, 4) &&
            !PlayerSession.Reaches(body, ground, 3, middle + 3.6, 4));
        PlayerSimulation placed = new() { X = 3, Z = 4 };
        var standing = ground.Surface.Height(3, 4) + PlayerSimulation.StandGap + PlayerCameraRig.BodyHeight / 2;
        check("Before its first step a body reaches from the ground",
            PlayerSession.Reaches(placed, ground, 3, standing + 3.4, 4) && !PlayerSession.Reaches(placed, ground, 3, standing + 3.6, 4));

        check("The pointer marks what a click would accept: in reach and not collected yet",
            PlayerSession.Collectable(body, ground, 4, middle, 4, false) && !PlayerSession.Collectable(body, ground, 4, middle, 4, true) &&
            !PlayerSession.Collectable(body, ground, 9, middle, 4, false));
        check("Nothing is marked outside collect mode",
            PlayerSession.Previews(body, "collect") && !PlayerSession.Previews(body, "place") && !PlayerSession.Previews(body, null));

        check("The mark is slightly larger than its object and lies just above the ground",
            PlayerSession.MarkScale is > 1 and < 1.1 && PlayerSession.MarkLift is > 0 and < .1);
        check("the mark of what can be collected is golden and lets the object show",
            WorldCollectMark.Glow is { X: .95f, Y: .75f, Z: .20f } && WorldCollectMark.Opacity == .45f);
        check("the ring on collectable ground is thin and round",
            WorldCollectMark.RingThickness == .06f && WorldCollectMark.RingSides == 32);

        check("A point too far is refused and starts nothing",
            session.Collect(body, ground, "dig", 9, middle, 4, false, false, false) == (false, WorldInteraction.TooFar) && !session.Action.Active);
        check("What was already collected is refused",
            session.Collect(body, ground, "gather", 4, middle, 4, true, false, false) == (false, WorldInteraction.AlreadyCollected) && !session.Action.Active);
        check("With an object in hand nothing starts and nothing is said",
            session.Collect(body, ground, "dig", 4, middle, 4, false, true, false) == (false, null) && !session.Action.Active);
        body.Frozen = true;
        check("A frozen player collects nothing and gets no message",
            session.Collect(body, ground, "dig", 9, middle, 4, false, false, false) == (false, null) && !session.Action.Active);
        check("Nothing is marked for a frozen player", !PlayerSession.Previews(body, "collect"));
        body.Frozen = false;
        check("A point in reach starts the action towards it",
            session.Collect(body, ground, "dig", 4, middle, 5, false, false, false) == (true, null) && session.Action is { Active: true, X: 4, Z: 5 });
        session.Collect(body, ground, "dig", 9, middle, 4, false, false, false);
        check("A refused click keeps the action playing", session.Action is { Active: true, X: 4, Z: 5 });
        PlayerCollectEventsChecks.Run(check, ground);
    }
}
