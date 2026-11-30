using Ultima.Npc;

namespace Ultima.Pages;

public partial class Index
{
    private bool _restoringGuardianProposal;

    private async Task RestoreGuardianProposalAsync(int opening)
    {
        var token = _browserLifetime.Token;
        _restoringGuardianProposal = true;
        try
        {
            var recovered = await WorkshopService.ReadLatestGardenRecoveryAsync(token);
            if (token.IsCancellationRequested || _conversationOpening != opening || !GuardianOpen || recovered is null)
                return;
            var (result, engine) = recovered.Value;
            _guardianProposal = result.Proposal;
            _proposalRuntime = engine == "cpu" ? CpuRuntime() : new(engine, "unknown");
            Dispatch(new ReplyArrived(NowMs(), result.Reply, result.Source, Restored: true));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            if (_conversationOpening == opening)
            {
                _restoringGuardianProposal = false;
                if (!token.IsCancellationRequested) StateHasChanged();
            }
        }
    }
}
