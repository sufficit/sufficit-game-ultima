namespace Ultima.Npc;

// What the browser speech synthesis reads aloud for a dialogue line: clipped text, rate and pitch.
// The Guardian speaks a little higher; every voice is slightly faster than the default.
public sealed record SpeechCue(string Text, double Rate, double Pitch)
{
    public const int MaximumLength = 400;
    public const double SpeakingRate = 1.03;
    public const double GuardianPitch = 1.15;

    public static SpeechCue For(string? text, string? speaker)
    {
        var clipped = text ?? "";
        if (clipped.Length > MaximumLength) clipped = clipped[..MaximumLength];
        var guardian = speaker?.Contains("Guardi", StringComparison.OrdinalIgnoreCase) == true;
        return new(clipped, SpeakingRate, guardian ? GuardianPitch : 1);
    }
}
