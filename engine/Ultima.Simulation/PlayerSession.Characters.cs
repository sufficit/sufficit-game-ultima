namespace Ultima.Terrain;

// Where the player, the guide and the companion stand for the collisions between bodies.
internal sealed partial class PlayerSession
{
    /// <summary>
    /// Stands the three characters on the ground and returns the guide's height. A character the current situation
    /// does not have never blocks the player.
    /// </summary>
    internal double PlaceCharacters(PlayerSimulation body, WorldCompanion companion, WorldGround ground)
    {
        var guideY = WorldGuide.Height(ground);
        companion.Stand(ground);
        SetCharacterPositions(body.X, ground.Surface.Height(body.X, body.Z) + PlayerSimulation.StandGap, body.Z,
            WorldGuide.X, guideY, WorldGuide.Z, companion.X, companion.Y, companion.Z);
        var mechanics = WorldMechanics.Current;
        if (!mechanics.Guide) Characters.Remove(PlayerCharacterSpace.Guide);
        if (!mechanics.Companion) Characters.Remove(PlayerCharacterSpace.Companion);
        return guideY;
    }
}
