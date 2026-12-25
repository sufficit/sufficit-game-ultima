using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Environments;
using Ultima.Npc;
using Ultima.Windows;

namespace Ultima.Pages;

/// <summary>Conversations with the guide and the companion of an authored room (content.dialogue), on the Graphics scene.</summary>
public partial class EnvironmentBrowser
{
    // The names the scene knows its characters by; the name shown may be another.
    private const string GuideSpeaker = "Guardiã do Jardim", CompanionSpeaker = "Andarilho";

    private readonly WindowState _talkState = new();
    private NpcScheduler? _npc;
    private DialogView? _talk;
    private ElementReference _canvas;
    private bool _nearGuide, _nearCompanion;

    private DialogueSettings? Dialogue => _environment?.Content?.Dialogue;

    // Who the hint names: the guide first, as the scheduler chooses.
    private string? TalkPartner => _interiorGraphics is null || _talk is not null ? null
        : _nearGuide && Dialogue?.Guide is { } guide ? guide.Name ?? GuideSpeaker
        : _nearCompanion && Dialogue?.Companion is { } companion ? companion.Name ?? CompanionSpeaker : null;

    private static AuthoredBrain? Brain(CharacterDialogue? dialogue, string speaker) => dialogue is null ? null
        : new(dialogue.Name ?? speaker, dialogue.Lines,
            [.. (dialogue.Topics ?? []).Select(topic => new DialogTopic(topic.Id, topic.Prompt, topic.Reply))]);

    private void SetNear(bool? guide, bool? companion) => _ = InvokeAsync(() =>
    {
        (_nearGuide, _nearCompanion) = (guide ?? _nearGuide, companion ?? _nearCompanion);
        if (Dialogue is not null) StateHasChanged();
    });

    private static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private Task InteractAsync()
    {
        if (_disposed || _interiorGraphics is null || Dialogue is not { } dialogue) return Task.CompletedTask;
        _npc ??= new(Brain(dialogue.Guide, GuideSpeaker), Brain(dialogue.Companion, CompanionSpeaker));
        return SubmitAsync(new PlayerInteracted(NowMs()));
    }

    private async Task SubmitAsync(GameEvent e)
    {
        if (_npc is null) return;
        _npc.Submit(e);
        foreach (var decision in _npc.Tick(new(0, 0, _nearGuide, _nearCompanion, _talk is not null, false, NowMs())))
        {
            if (decision.View is { } view) _talk = view.CurrentLine >= 0 ? view : null;
            StateHasChanged();
            foreach (var command in decision.Commands)
            {
                switch (command)
                {
                    case OpenDialog:
                        _panelOpen = false;
                        await FreezeAsync(true, decision.View!.NpcId);
                        break;
                    case Npc.CloseDialog:
                        await EndTalkAsync();
                        break;
                    case ShowLine(int index):
                        var line = decision.View!.Lines[index];
                        await JS.InvokeVoidAsync("game.characterDialogueLine", line.Speaker, line.Text.Length);
                        break;
                }
            }
        }
    }

    private Task TalkActionAsync(string action)
    {
        const string topic = "topic:";
        return action.StartsWith(topic, StringComparison.Ordinal) ? SubmitAsync(new DialogTopicSelected(NowMs(), action[topic.Length..]))
            : action == "advance" ? InteractAsync()
            : action == "close" ? CloseTalkAsync() : Task.CompletedTask;
    }

    private async Task CloseTalkAsync()
    {
        if (_talk is null) return;
        await SubmitAsync(new DialogClosedByPlayer(NowMs()));
        await EndTalkAsync();
    }

    private async Task EndTalkAsync()
    {
        _talk = null;
        StateHasChanged();
        await FreezeAsync(false, null);
        await JS.InvokeVoidAsync("game.browser.focus", _canvas);
    }

    private ValueTask FreezeAsync(bool frozen, string? npc) => JS.InvokeVoidAsync("game.setFrozen", frozen,
        npc is null ? null : npc == NpcScheduler.WandererId ? CompanionSpeaker : GuideSpeaker);

    private WindowState TalkState()
    {
        _talkState.Conversation = _talk;
        _talkState.Text["advance"] = _talk!.CurrentLine + 1 < _talk.Lines.Count ? "Continuar · E/A" : "Encerrar · E/A";
        return _talkState;
    }
}
