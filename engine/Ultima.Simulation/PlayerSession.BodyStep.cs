namespace Ultima.Terrain;

// What the body follows in a frame, gathered the same way for every view.
internal sealed partial class PlayerSession
{
    /// <summary>
    /// The body's part of <see cref="AdvanceFrame"/>: the gait the view kept from its last frame, the partner of the open
    /// conversation and the action being played. Without a partner or an action their points are NaN.
    /// </summary>
    internal PlayerBodyStep BodyStep(double phase, double weight, double clock, double speech, int nameLength,
        WorldTalk talk, WorldCompanion companion)
    {
        var (partnerX, partnerZ) = talk.Place(companion);
        var clip = Action.Clip;
        return new(phase, weight, clock, speech, nameLength, partnerX, partnerZ, Action.X, Action.Z, Action.Elapsed,
            clip?.Duration ?? 0, clip?.Bend ?? 0, clip?.Reach ?? 0);
    }
}
