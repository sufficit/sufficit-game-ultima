using Ultima.Terrain;

// How a character's state reads from its body is decided with no scene, page or graphics card.
internal static class WorldCastStanceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var raised = WorldCastStance.For("waiting");
        check("Waiting raises only the right arm",
            raised.Name == "raised-hand" && raised.Left == default && raised.Right.Pitch == -2.7);
        var (folded, hips, slumped) = (WorldCastStance.For("queued"), WorldCastStance.For("paused"), WorldCastStance.For("failed"));
        check("Folded arms, hands on the hips and a slumped body use both arms alike",
            folded.Name == "folded-arms" && hips.Name == "hands-on-hips" && slumped.Name == "slumped" &&
            folded.Left == folded.Right && hips.Left == hips.Right && slumped.Left == slumped.Right &&
            slumped.Torso == .24 && slumped.Head == .42);
        check("Being away and unknown states keep the idle pose",
            WorldCastStance.For("away") == new WorldCastStance("facing-out", 0, 0, default, default) &&
            WorldCastStance.For(null) == new WorldCastStance("idle", 0, 0, default, default) &&
            WorldCastStance.For("other") == WorldCastStance.For(null));
        check("With no weight the body keeps its idle pose",
            hips.Over(.1, .2, .3, .4, 0) is { Torso: .1, Head: .2, Left: { Pitch: .3, Open: -.055, Elbow: 0 }, Right: { Pitch: .4, Open: .055, Elbow: 0 } });
        var (half, whole) = (hips.Over(.1, .2, .3, .4, .5), hips.Over(.1, .2, .3, .4, 1));
        check("A stance adds to the idle pose by its weight",
            Near(half.Torso, .085) && Near(whole.Torso, .07) && Near(whole.Head, .2) &&
            Near(half.Left.Pitch, .425) && Near(whole.Left.Pitch, .55) && Near(whole.Right.Pitch, .65) && Near(whole.Left.Elbow, -1.1));
        check("Both arms open outwards and turn inwards as mirror images",
            Near(whole.Left.Open, -.655) && Near(whole.Right.Open, .655) && Near(whole.Left.Turn, 1.3) && Near(whole.Right.Turn, -1.3));
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;
}
