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
    }
}
