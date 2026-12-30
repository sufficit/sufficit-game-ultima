using Ultima.Terrain;

// What a crowd walker shows and which limb carries it, with no scene, page or graphics card.
internal static class WorldCrowdBodyChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Each side of the legs and shoes of a crowd walker follows its own leg",
            WorldCrowdBody.Limb("legs", -.1f) == 1 && WorldCrowdBody.Limb("legs", .1f) == 2 &&
            WorldCrowdBody.Limb("shoes", -.1f) == 1 && WorldCrowdBody.Limb("shoes", .1f) == 2);
        check("The hands of a crowd walker follow their arms",
            WorldCrowdBody.Limb("arm-left", .1f) == 3 && WorldCrowdBody.Limb("hand-left", .1f) == 3 &&
            WorldCrowdBody.Limb("arm-right", -.1f) == 4 && WorldCrowdBody.Limb("hand-right", -.1f) == 4);
        check("The rest of a crowd walker follows the trunk",
            new[] { "torso", "head", "eyes", "hair" }.All(group => WorldCrowdBody.Limb(group, -.1f) == 0));
        check("A distant crowd walker loses only its eyes and hands",
            !WorldCrowdBody.ShowsCoarse("eyes") && !WorldCrowdBody.ShowsCoarse("hand-left") && !WorldCrowdBody.ShowsCoarse("hand-right") &&
            new[] { "torso", "head", "hair", "legs", "shoes", "arm-left", "arm-right" }.All(WorldCrowdBody.ShowsCoarse));
        check("A crowd walker turns coarse before it disappears", WorldCrowdBody.CoarseFrom < WorldCrowdBody.DrawDistance);
        check("A crowd walker has a rough surface", WorldCrowdBody.Roughness == .9f);
    }
}
