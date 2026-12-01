using Ultima.Npc;

internal static class SpeechCueChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var guardian = SpeechCue.For("Bem-vindo ao jardim.", "Guardiã");
        var wanderer = SpeechCue.For(new string('a', 450), "Andarilho");
        check("The Guardian speaks higher, every voice slightly faster, and long lines are clipped to 400 characters",
            guardian is { Text: "Bem-vindo ao jardim.", Rate: 1.03, Pitch: 1.15 } &&
            wanderer.Text.Length == 400 && wanderer.Pitch == 1 && SpeechCue.For(null, null).Text == "");
    }
}
