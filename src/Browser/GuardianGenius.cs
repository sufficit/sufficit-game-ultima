using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class GuardianGenius(IJSRuntime js) : IAsyncDisposable
{
    internal const string SourcePrefix = "Genius local";
    // llama.cpp uses -1 to generate until the runtime stops naturally.
    private const int UnlimitedPrediction = -1;
    private Task<IJSObjectReference>? _module;

    internal async Task<ConversationTurnResult> ReplyAsync(Guid turnId, string prompt, string text, string engine, CancellationToken token, Func<string, string>? interpret = null, string? toolsJson = null,
        Func<InferenceRequest, string, CancellationToken, Task<(InferenceRequest Request, string Tools)?>>? observe = null,
        Func<GardenTurnRecovery?>? recovery = null)
    {
        var module = await ModuleAsync();
        var id = await module.InvokeAsync<string>("npcConversationId", token, Ultima.Npc.NpcScheduler.GuardianId);
        var runtime = new ConversationRuntime(new IndexedConversationStorage(module, recovery));
        var requestId = Guid.NewGuid().ToString("N");
        try
        {
            var result = await runtime.StreamEventsTurnAsync(id, turnId, prompt, text, InferAsync,
                static (_, _) => ValueTask.CompletedTask,
                interpret is null ? null : (answer, _) => ValueTask.FromResult<string?>(interpret(answer)), token);
            return result.Status == ConversationTurnStatus.CommitUnconfirmed
                ? await ConfirmSavedReplyAsync(module, id, result, token)
                : result;
        }
        finally
        {
            if (token.IsCancellationRequested)
            {
                try { await module.InvokeVoidAsync("cancel", CancellationToken.None, requestId); }
                catch (Exception ex) when (ex is JSException or ObjectDisposedException) { /* Browser teardown. */ }
            }
        }
        async IAsyncEnumerable<ModelResponseEvent> InferAsync(InferenceRequest request,
            [EnumeratorCancellation] CancellationToken ct)
        {
            var (output, finish) = await GenerateAsync(request, toolsJson, ct);
            if (finish is not { IsIncomplete: true } && observe is not null && output is not null
                && await observe(request, output, ct) is { } followUp)
                (output, finish) = await GenerateAsync(followUp.Request, followUp.Tools, ct);
            if (output is not null) yield return new ModelTextDelta(output);
            if (finish is not null) yield return finish;
        }

        async ValueTask<(string? Text, ModelResponseFinished? Finish)> GenerateAsync(
            InferenceRequest request, string? tools, CancellationToken ct)
        {
            var response = await module.InvokeAsync<JsonElement>("generate", ct, requestId, engine,
                JsonSerializer.Serialize(request, GuardianGeniusJson.Default.InferenceRequest), UnlimitedPrediction, tools, true);
            if (response.ValueKind != JsonValueKind.Object) return (null, null);
            var text = response.GetProperty("text");
            var finish = response.GetProperty("finishReason").GetString() switch
            {
                "length" => ModelResponseFinishReason.LengthLimit,
                "content_filter" => ModelResponseFinishReason.ContentFiltered,
                "stop" => ModelResponseFinishReason.Stop,
                "tool_calls" => ModelResponseFinishReason.ToolCalls,
                null => (ModelResponseFinishReason?)null,
                _ => ModelResponseFinishReason.Unknown,
            };
            return (text.GetString(), finish is { } reason ? new(reason) : null);
        }
    }

    internal async Task RememberTurnAsync(string npc, Guid turnId, string text, string reply, CancellationToken token)
    {
        if (token.IsCancellationRequested || string.IsNullOrWhiteSpace(reply)) return;
        try
        {
            var module = await ModuleAsync();
            var id = await module.InvokeAsync<string>("npcConversationId", token, npc);
            await new ConversationRuntime(new IndexedConversationStorage(module))
                .RecordTurnAsync(id, turnId, text, reply, token);
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or JsonException or OperationCanceledException)
        {
            // The visible game reply remains available when browser storage cannot be written.
        }
    }

    internal async Task<ConversationTurn[]> HistoryAsync(string npc, CancellationToken token)
    {
        try
        {
            var module = await ModuleAsync();
            var id = await module.InvokeAsync<string>("npcConversationId", token, npc);
            return await new ConversationRuntime(new IndexedConversationStorage(module)).HistoryAsync(id, token);
        }
        catch (Exception ex) when (ex is JSException or JsonException or OperationCanceledException) { return []; }
    }

    public async Task<string?> MemoryCommandAsync(string text, CancellationToken token)
    {
        var trimmed = text.Trim();
        var end = 0;
        while (end < trimmed.Length && !char.IsWhiteSpace(trimmed[end])) end++;
        var command = trimmed[..end].ToLowerInvariant();
        if (command == "/memórias") command = "/memorias";
        if (command is not ("/lembrar" or "/memorias")) return null;
        try
        {
            var module = await ModuleAsync();
            return await module.InvokeAsync<string>("handleMemoryCommand", token, command, trimmed[end..].Trim());
        }
        catch (JSException) { return "Não consegui acessar a memória neste navegador."; }
    }

    private async Task<IJSObjectReference> ModuleAsync()
    {
        var import = _module ??= js.InvokeAsync<IJSObjectReference>("import", "./js/guardian-genius.mjs").AsTask();
        try { return await import; }
        catch
        {
            if (ReferenceEquals(_module, import)) _module = null;
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is { IsCompletedSuccessfully: true })
            await (await _module).DisposeAsync();
    }
}
