using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed class Backpack(IJSRuntime js)
{
    private readonly SemaphoreSlim _refresh = new(1);
    private int _appliedCount = -1;

    public event Action<Dictionary<string, int>>? Changed;
    public event Action<string>? Status;
    /// <summary>A resource entered the bag for the first time.</summary>
    public event Action<CollectedResource>? Collected;

    public async Task SynchronizeAsync()
    {
        await _refresh.WaitAsync();
        try
        {
            var entries = await js.InvokeAsync<CollectedResource[]>("game.backpack.read");
            if (entries.Length <= _appliedCount) return;
            await js.InvokeVoidAsync("game.setCollectedResources", (object)entries);
            _appliedCount = entries.Length;
            Changed?.Invoke(entries.GroupBy(entry => entry.Item, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
        }
        catch (JSException)
        {
            Status?.Invoke("A mochila não conseguiu acessar o armazenamento deste navegador.");
        }
        finally { _refresh.Release(); }
    }

    public async Task CollectAsync(CollectedResource resource, GroundPoint? point)
    {
        var soil = resource.Kind == "soil";
        var entry = soil && string.IsNullOrEmpty(resource.Id)
            ? resource with { Id = $"dig:{Guid.NewGuid():N}" }
            : resource;
        string result;
        try
        {
            result = await js.InvokeAsync<string>("game.backpack.add", entry);
        }
        catch (JSException)
        {
            Status?.Invoke("A coleta não pôde ser salva. O recurso continua no cenário.");
            return;
        }

        await SynchronizeAsync();
        Status?.Invoke(result == "added" ? $"+1 {resource.Item}" : "Esse recurso já foi coletado.");
        if (result == "added") Collected?.Invoke(entry);
    }

    /// <summary>Puts a reward in the bag once; its id must be stable.</summary>
    public async Task GrantAsync(CollectedResource reward)
    {
        try { await js.InvokeAsync<string>("game.backpack.add", reward); }
        catch (JSException)
        {
            Status?.Invoke("A recompensa não pôde ser salva. Recarregue a página para tentar de novo.");
            return;
        }
        await SynchronizeAsync();
    }
}
