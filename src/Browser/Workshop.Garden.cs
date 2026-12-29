using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private const string GardenRoute = "/v1/game/garden";
    private const string OfflineGarden = "Conecte-se ao servidor do jogo para aplicar alterações no jardim.";
    internal async Task<GuardianTurnResult> TalkToGuardianAsync(
        Guid turnId, string text, bool gpu, bool cpu, GardenModelProposal? pending, bool awaitingClarification, CancellationToken token)
    {
        if (await _genius.MemoryCommandAsync(text, token) is { } reply)
            return new(reply, GuardianGenius.SourcePrefix);
        var local = gpu || cpu;
        try
        {
            var endpoint = await EndpointAsync(token);
            if (string.IsNullOrEmpty(endpoint.Token))
                return await TalkOfflineAsync(turnId, text, gpu, cpu, token);
            if (local)
                return await ProposeGardenToolAsync(endpoint, turnId, text, gpu ? "gpu" : "cpu", pending, awaitingClarification, token);
            // Preview support is required before starting a hosted background turn.
            var protocol = await GetAsync<JsonElement>(endpoint, GardenRoute + "/context", 8, token);
            if (protocol.ValueKind != JsonValueKind.Object ||
                !protocol.TryGetProperty("toolProposalsSupported", out var required) || required.ValueKind != JsonValueKind.True)
                return GuardianTurnResult.Retry("A IA do servidor ainda não oferece prévias de edição.");

            // The game server keeps the hosted conversation context for follow-up requests.
            using var message = JsonContent.Create(new { message = text, preview = true });
            var turn = await SendAsync<JsonElement>(endpoint, HttpMethod.Post, GardenRoute + "/dialog", message, null, token);
            if (turn.ValueKind != JsonValueKind.Object)
                return GuardianTurnResult.Retry("O jardim retornou uma resposta inválida. Confira o cenário antes de tentar novamente.");
            var source = turn.TryGetProperty("source", out var origin) && origin.ValueKind == JsonValueKind.String && origin.GetString() == "garden"
                ? "Oficina do jardim" : "IA do servidor";
            if (ReadReply(turn) is not { } serverReply)
                return GuardianTurnResult.Retry("O jardim não confirmou o pedido. Confira o cenário antes de tentar novamente.", source);
            if (turn.TryGetProperty("model", out var model) && model.ValueKind == JsonValueKind.Object)
            {
                var shape = ReadShapeProposal(model.TryGetProperty("asset", out _) ? ReshapeModelTool : CreateModelTool, model)
                    with { CallId = turnId.ToString("N"), OperationId = turnId };
                return new(shape.Preview, source, KeepDraft: true, Proposal: shape);
            }
            if (turn.TryGetProperty("actions", out var actions) && actions.ValueKind == JsonValueKind.Array && actions.GetArrayLength() > 0)
            {
                var proposal = new GardenModelProposal(turn.Clone(),
                    $"Proponho {actions.GetArrayLength()} alterações no jardim. Quer aplicar?", IsPlan: true)
                {
                    CallId = turnId.ToString("N"),
                    OperationId = turnId,
                };
                return new(proposal.Preview, source, KeepDraft: true, Proposal: proposal);
            }
            return new(serverReply, source);
        }
        catch (WorkshopException ex) when (!token.IsCancellationRequested)
        {
            var source = local ? GuardianGenius.SourcePrefix : "";
            return ex.Code switch
            {
                "ai_unavailable" when gpu || cpu => GuardianTurnResult.Retry("A IA local está ativa, mas não gerou um plano válido para este pedido. Tente pedir uma mudança por vez.", source),
                "ai_unavailable" => GuardianTurnResult.Retry("A IA do servidor está indisponível. Tente novamente em instantes.", source),
                "guardian_out_of_reach" => GuardianTurnResult.Retry("Aproxime-se de mim para conversar sobre o jardim.", source),
                "invalid_ai_response" => GuardianTurnResult.Retry("Não consegui interpretar o pedido. Tente descrevê-lo de outra forma.", source),
                "rate_limited" => GuardianTurnResult.Retry("Dê-me um instante antes de fazer outro pedido.", source),
                _ when ex.StatusCode == HttpStatusCode.BadRequest => GuardianTurnResult.Retry($"O jardim recusou estas mudanças ({ex.Code ?? "pedido inválido"}).", source),
                _ => GuardianTurnResult.Retry("Não consegui acessar a Oficina do jardim.", source)
            };
        }
        catch (Exception ex) when (!token.IsCancellationRequested && ex is HttpRequestException or JSException or JsonException or OperationCanceledException)
        {
            return GuardianTurnResult.Retry("Não consegui confirmar o pedido com a Oficina do jardim. Confira o cenário antes de tentar novamente.",
                local ? GuardianGenius.SourcePrefix : "");
        }
    }

    private async Task<GuardianTurnResult> TalkOfflineAsync(
        Guid turnId, string text, bool gpu, bool cpu, CancellationToken token)
    {
        if (!gpu && !cpu)
            return GuardianTurnResult.Retry("Conecte-se ao servidor do jogo para conversar com a Guardiã.");
        var prompt = ProfileText(await GuardianProfileAsync(token), "offline");
        if (gpu && LocalReply(await GenerateLocalAsync(turnId, prompt, text, "gpu", token, OfflineReply), "gpu") is { } gpuReply)
            return gpuReply;
        if (cpu && LocalReply(await GenerateLocalAsync(turnId, prompt, text, "cpu", token, OfflineReply), "cpu") is { } cpuReply)
            return cpuReply;
        var failure = GuardianTurnResult.Retry($"A IA local não conseguiu responder. {OfflineGarden}", GuardianGenius.SourcePrefix)
            with { QualityOutcome = "generation_failed" };
        return failure;
    }

    private static string OfflineReply(string reply) => $"{Limit(reply, 300)} {OfflineGarden}";

    private static string GeniusSource(string engine) => $"{GuardianGenius.SourcePrefix} · {engine.ToUpperInvariant()}";

    private static GuardianTurnResult? LocalReply(ConversationTurnResult result, string engine)
    {
        var source = GeniusSource(engine);
        return result.Status switch
        {
            ConversationTurnStatus.Completed => new(result.Reply!, source, HistoryStatus: result.Status),
            ConversationTurnStatus.IncompleteResponse =>
                GuardianTurnResult.Retry("A IA local interrompeu a resposta antes de concluir. Tente novamente.", source)
                    with { HistoryStatus = result.Status, QualityOutcome = "generation_failed" },
            ConversationTurnStatus.CommitUnconfirmed => UnconfirmedGuardianReply(source),
            ConversationTurnStatus.Conflict or ConversationTurnStatus.Cancelled =>
                GuardianTurnResult.Retry("Não consegui concluir o pedido. Tente novamente.", source)
                    with { HistoryStatus = result.Status },
            _ => null
        };
    }

    private static GuardianTurnResult UnconfirmedGuardianReply(string source) =>
        GuardianTurnResult.Retry("Não consegui confirmar se a resposta foi salva. Confira a conversa antes de enviar novamente.", source)
            with { HistoryStatus = ConversationTurnStatus.CommitUnconfirmed };

    private async Task<ConversationTurnResult> GenerateLocalAsync(Guid turnId, string prompt, string text,
        string engine, CancellationToken token, Func<string, string>? interpret = null)
    {
        try { return await _genius.ReplyAsync(turnId, prompt, text, engine, token, interpret ?? (reply => Limit(reply, 300))); }
        catch (Exception ex) when (!token.IsCancellationRequested &&
            ex is JSException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            return new(turnId, ConversationTurnStatus.RecoverableFailure);
        }
    }

    private async Task<GuardianTurnResult> GardenReplyAsync(JsonElement result, string? reply, string source,
        CancellationToken token)
    {
        if (result.ValueKind != JsonValueKind.Object)
            return GuardianTurnResult.Retry("O jardim retornou uma resposta inválida. Confira o cenário antes de tentar novamente.", source);

        var confirmed = result.TryGetProperty("applied", out var count) && count.ValueKind == JsonValueKind.Number &&
            count.TryGetInt32(out var applied) && applied > 0;
        if (result.TryGetProperty("map", out var map))
        {
            long? revision = map.ValueKind == JsonValueKind.Object && map.TryGetProperty("revision", out var rev) &&
                rev.TryGetInt64(out var value) ? value : null;
            try { if (maps.Accept(revision)) await js.InvokeVoidAsync("game.live.paintMap", token, map); }
            catch (JSException) when (!token.IsCancellationRequested)
            {
                // The server receipt remains authoritative when the local refresh fails.
                if (confirmed) return new("O servidor aplicou as mudanças. Recarregue a página para atualizar o cenário.", source);
            }
        }
        if (confirmed) return new(reply is null ? "Apliquei as mudanças no jardim." : $"Apliquei as mudanças no jardim. {reply}", source);
        return GuardianTurnResult.Retry("O jardim não confirmou nenhuma alteração. Confira o cenário antes de tentar novamente.", source);
    }

    private static string? ReadReply(JsonElement value) => value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty("reply", out var property) && property.ValueKind == JsonValueKind.String &&
        property.GetString()?.Trim() is { Length: > 0 } text ? Limit(text, 340) : null;
}
