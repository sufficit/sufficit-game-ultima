using System.Text.Json;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class GuardianGenius
{
    internal async Task<GardenTurnRecovery?> ReadGardenRecoveryAsync(string scope, Guid? turnId, CancellationToken token)
    {
        var module = await ModuleAsync();
        var json = await module.InvokeAsync<string?>("readRecovery", token, scope, turnId?.ToString("D"));
        return json is null ? null : JsonSerializer.Deserialize(json, GuardianGeniusJson.Default.GardenTurnRecovery);
    }

    internal async Task<bool> ChangeGardenRecoveryAsync(string scope, Guid turnId, string from, string to,
        CancellationToken token)
    {
        var module = await ModuleAsync();
        return await module.InvokeAsync<string?>("changeRecovery", token, scope, turnId.ToString("D"), from, to) is not null;
    }
}
