using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Browser;

namespace Ultima.Pages;

public partial class Index
{
    [SupplyParameterFromQuery(Name = "guardian")] private string? GuardianInference { get; set; }

    private string _wandererDraft = string.Empty;
    private string ConversationDraft => GuardianOpen ? _dialogDraft : _wandererDraft;

    private void UpdateDialogueDraft(string value)
    {
        if ((GuardianBusy && !_restoringGuardianProposal) || ConversationDraft == value) return;
        if (GuardianOpen) _dialogDraft = value;
        else _wandererDraft = value;
    }

    private async Task<GuardianTurnResult> RunGuardianTurnAsync(Guid turnId, string text,
        GardenModelProposal? pending, Action<GuardianRuntime> selectRuntime, CancellationToken token)
    {
        if (!string.Equals(GuardianInference, "local", StringComparison.Ordinal))
        {
            selectRuntime(new("server", "unknown"));
            return await WorkshopService.TalkToGuardianAsync(turnId, text, false, false, pending, _guardianNeedsClarification, token);
        }

        await RefreshLocalAiAsync(token);
        if (_aiState != "ready" && _aiCpuState == "off")
            await ResumeLocalAiAsync("aiCpu", token);

        var gpu = _aiState == "ready";
        var cpu = _aiCpuState == "ready";
        var cpuRuntime = CpuRuntime();
        selectRuntime(gpu ? new("gpu", "unknown") : cpu ? cpuRuntime : new("server", "unknown"));
        var result = await WorkshopService.TalkToGuardianAsync(turnId, text, gpu, cpu, pending, _guardianNeedsClarification, token);
        // Offline dialogue can fall back from GPU to CPU.
        if (result.Source == GuardianGenius.SourcePrefix + " · CPU") selectRuntime(cpuRuntime);
        if (result.Source == GuardianGenius.SourcePrefix && !result.KeepDraft) selectRuntime(new("local", "none"));
        return result;
    }

    private async Task ResumeLocalAiAsync(string engine, CancellationToken token)
    {
        await JS.InvokeVoidAsync($"game.{engine}.resume", token);
        await RefreshLocalAiAsync(token);
    }
}
