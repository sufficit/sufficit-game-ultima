namespace Ultima.Environments;

/// <summary>What the guide and the companion of an authored room say; one left out offers no conversation.</summary>
public sealed record DialogueSettings(CharacterDialogue? Guide = null, CharacterDialogue? Companion = null)
{
    internal bool IsValid() => Guide?.IsValid() != false && Companion?.IsValid() != false;
}
