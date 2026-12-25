namespace Ultima.Environments;

/// <summary>One question the player may ask and its written answer.</summary>
public sealed record DialogueTopicSettings(string Id, string Prompt, string Reply)
{
    internal bool IsValid() => EnvironmentDefinition.ValidId(Id) && CharacterDialogue.Text(Prompt, 120) && CharacterDialogue.Text(Reply, 500);
}
