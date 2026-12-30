using Ultima.Terrain;

// The look of a room's surfaces is decided with no scene, page or graphics card.
internal static class WorldRoomFinishChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var plain = new WorldRoomFinish(1, .76f, 0, false);
        check("A box with no finish is plain and matte", WorldRoomFinish.Of(null) == plain && !plain.SeeThrough);
        check("An unknown finish is plain too", WorldRoomFinish.Of("marble") == plain && WorldRoomFinish.Of("Glass") == plain);
        check("Only glass is seen through, and it is smooth", WorldRoomFinish.Of("glass") is { SeeThrough: true, Opacity: .25f, Roughness: .12f, Glow: 0 });
        check("A light glows more than a screen", WorldRoomFinish.Of("light").Glow == .8f && WorldRoomFinish.Of("screen").Glow == .45f);
        check("Wood, carpet and stone have a picture and nothing else changes",
            new[] { "wood", "carpet", "stone" }.All(finish => WorldRoomFinish.Of(finish) == plain with { Pictured = true }));
        check("Glass, light and screen have no picture",
            new[] { "glass", "light", "screen" }.All(finish => !WorldRoomFinish.Of(finish).Pictured));
    }
}
