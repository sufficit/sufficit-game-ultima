using System.Text.Json;
using Microsoft.JSInterop;
using Ultima.Browser;
using Ultima.Missions;
using Ultima.Npc;

namespace Ultima.Pages;

public partial class Index
{
    private const string MissionKey = "ultima.missao.v1";
    private GardenMission? _mission;   // null until the saved progress is read
    private bool _placing;

    private async Task StartMissionAsync()
    {
        GardenMission? saved = null;
        try
        {
            if (await JS.InvokeAsync<string?>("game.browser.read", MissionKey) is { } json)
                saved = JsonSerializer.Deserialize(json, LocalPreferencesJson.Default.GardenMission);
        }
        catch (Exception ex) when (ex is JSException or JsonException) { /* starts over */ }
        _mission = GardenMission.Restore(saved);
        BackpackState.Collected += OnMissionCollected;
        WorkshopService.Placed += OnMissionPlaced;
        // The bag refuses a repeated id, so this only restores a reward lost between the two saves.
        if (_mission.Stage == MissionStage.Done) await GrantMissionRewardAsync();
        Dispatch(new GuardianTopicsChanged(NowMs(), _mission.Topics()));
        StateHasChanged();
    }

    private void StopMission()
    {
        BackpackState.Collected -= OnMissionCollected;
        WorkshopService.Placed -= OnMissionPlaced;
    }

    private void OnMissionCollected(CollectedResource resource) =>
        _ = InvokeAsync(() => AdvanceMissionAsync(mission => mission.Collect(resource.Kind)));

    private void OnMissionPlaced(string asset) =>
        _ = InvokeAsync(() => AdvanceMissionAsync(mission => mission.Plant(asset)));

    private async Task AdvanceMissionAsync(Func<GardenMission, GardenMission> step)
    {
        if (_mission is not { } before || step(before) is var next && ReferenceEquals(before, next)) return;
        _mission = next;
        if (before.Stage != next.Stage) Dispatch(new GuardianTopicsChanged(NowMs(), next.Topics()));
        StateHasChanged();
        await JS.InvokeVoidAsync("game.browser.write", MissionKey,
            JsonSerializer.Serialize(next, LocalPreferencesJson.Default.GardenMission));
        if (before.Stage == next.Stage) return;
        if (next.Stage is MissionStage.Planting or MissionStage.Returning)
        {
            await BuildModeAsync("off");
            Snackbar.Info(next.Objective());
        }
        else if (next.Stage == MissionStage.Done) await GrantMissionRewardAsync();
        StateHasChanged();
    }

    private Task GrantMissionRewardAsync() =>
        BackpackState.GrantAsync(new(GardenMission.RewardId, GardenMission.RewardItem, "reward", null, null, null));

    private async Task ToggleMissionPlantingAsync()
    {
        await BuildModeAsync(_placing ? "off" : "place", _placing ? null : new { asset = GardenMission.FlowerAsset });
        if (_placing) Snackbar.Info("Clique ou toque no chão para plantar as flores.");
    }

    private Task DismissMissionAsync() => AdvanceMissionAsync(mission => mission.Dismiss());
}
