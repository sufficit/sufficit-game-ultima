using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private const string CustomizeModelTool = "customize_model";
    private const string SubmitGardenPlan = "submit_garden_plan";
    private const string GardenPlanTool = """
        {"type":"function","function":{"name":"submit_garden_plan",
        "description":"Propose placement, landscape work or a batch of edits from the garden catalog.",
        "parameters":{"type":"object","properties":{"reply":{"type":"string"},
        "actions":{"type":"array","items":{"type":"object","properties":{
          "action":{"type":"string","enum":["place","customize","remove","turn_on","turn_off","paint","sculpt","path"]}},
          "required":["action"]}}},
        "required":["reply","actions"],"additionalProperties":false}}}
        """;
    private static string ModelTool(Dictionary<string, GardenProperty> properties)
    {
        return JsonSerializer.Serialize(new
        {
            type = "function",
            function = new
            {
                name = CustomizeModelTool,
                description = "Edit one existing model property listed in the catalog.",
                parameters = new
                {
                    type = "object",
                    properties = new
                    {
                        property = new { type = "string", @enum = properties.Keys },
                        operation = new { type = "string", @enum = new[] { "add", "set" } },
                        uid = new { type = "string", description = "Observed instance UID, if the edit targets one specific object" },
                        value = new { type = "number", description = "Numeric amount in the property's unit" }
                    },
                    required = new[] { "property", "operation", "value" },
                    additionalProperties = false
                }
            }
        });
    }

    private async Task<GuardianTurnResult> ProposeGardenToolAsync(Endpoint endpoint, Guid turnId, string text, string engine,
        GardenModelProposal? pending, bool awaitingClarification, CancellationToken token)
    {
        var source = GeniusSource(engine);
        var failure = "context_failed";
        var properties = new Dictionary<string, GardenProperty>(StringComparer.Ordinal);
        try
        {
            var profile = await GuardianProfileAsync(token);
            var result = await GetAsync<JsonElement>(endpoint, GardenRoute + "/tools", 8, token);
            AddProperties(result.GetProperty("models"), properties);
            var inspect = result.TryGetProperty("sceneInspectionSupported", out var capability) && capability.ValueKind == JsonValueKind.True;

            var catalog = await GetAsync<JsonElement>(endpoint, GardenRoute, 8, token);
            var instructions = ProfileText(profile, "localTools") + "\n" + ProfileText(profile, "examples");
            if (pending is not null)
                instructions += "\n" + ProfileText(profile, "pendingProposal") + pending.Preview;
            if (catalog.ValueKind == JsonValueKind.Object)
            {
                var sceneCatalog = new JsonObject();
                foreach (var key in new[] { "scope", "limits", "families" })
                    if (catalog.TryGetProperty(key, out var entry))
                        sceneCatalog.Add(key, JsonNode.Parse(entry.GetRawText()));
                instructions += "\n" + ProfileText(profile, "catalogHeading") + sceneCatalog.ToJsonString();
            }

            JsonElement? models = result.TryGetProperty("editableModels", out var editable) && editable.ValueKind == JsonValueKind.Array
                ? editable : null;
            if (models is { } shapes)
                instructions += "\n" + ProfileText(profile, "modelTools") + "\n" + shapes.GetRawText();

            var baseInstructions = instructions;
            var nearby = inspect ? await ReadNearbySceneAsync() : null;
            if (nearby is not null)
                instructions += "\n" + ProfileText(profile, "nearbyScene") + nearby.ToJsonString();

            var tools = BuildGardenTools(properties, inspect, models);
            instructions += PropertyInstructions(profile, properties.Values);
            failure = "generation_failed";
            var scope = GardenRecoveryScope(endpoint);
            GardenModelProposal? proposal = null;
            var needsClarification = false;
            string? decodedInput = null;
            GardenModelOutput? decodedOutput = null;
            GardenModelOutput Decode(string output)
            {
                if (decodedOutput is not null && output == decodedInput) return decodedOutput;
                decodedOutput = GardenModelOutput.Read(output);
                decodedInput = output;
                return decodedOutput;
            }

            var turn = await _genius.ReplyAsync(turnId, instructions, text, engine, token, output =>
            {
                failure = "tool_rejected";
                var response = Decode(output);
                if (ReadClarification(response.Calls) is { } question)
                {
                    needsClarification = true;
                    return question;
                }
                proposal = ReadModelProposal(response.Calls, properties);
                failure = "turn_failed";
                if (proposal is not null)
                {
                    proposal = proposal with { CallId = CallId(response.Calls[0], turnId), OperationId = turnId, RecoveryScope = scope };
                    return proposal.Preview;
                }
                if (!awaitingClarification) return ReadToolReply(response.Text);
                needsClarification = true;
                return "Ainda não tenho uma proposta válida. Nenhuma alteração foi aplicada.";
            }, tools, RefineAsync, () => proposal is null ? null :
                new(turnId, scope, engine, proposal.Arguments, proposal.Preview, proposal.IsPlan, proposal.CallId, proposal.Property));
            if (turn.WasReplayed)
            {
                var entry = await _genius.ReadGardenRecoveryAsync(scope, turnId, token);
                if (entry is not null) return await RestoreGardenTurnAsync(endpoint, entry, token);
                return new(turn.Reply!, source, HistoryStatus: turn.Status);
            }
            if (turn.Status is ConversationTurnStatus.Completed)
                return new(turn.Reply!, source, KeepDraft: proposal is not null || needsClarification, Proposal: proposal,
                    QualityOutcome: needsClarification ? "no_change" : null, HistoryStatus: turn.Status)
                    { NeedsClarification = needsClarification };
            if (turn.Status is ConversationTurnStatus.CommitUnconfirmed)
                return UnconfirmedGuardianReply(source);
            if (turn.Status is ConversationTurnStatus.IncompleteResponse)
                return GuardianTurnResult.Retry(
                    "A IA local interrompeu a resposta antes de concluir. Nenhuma alteração foi aplicada.", source)
                    with { QualityOutcome = "generation_failed", HistoryStatus = turn.Status, NeedsClarification = awaitingClarification };
            return Failed() with { HistoryStatus = turn.Status };

            async Task<(InferenceRequest Request, string Tools)?> RefineAsync(InferenceRequest request, string output, CancellationToken ct)
            {
                failure = "tool_rejected";
                GardenModelOutput? response = null;
                try
                {
                    response = Decode(output);
                    if (inspect && ReadSceneCall(response.Calls) is { } call)
                    {
                        var arguments = GardenModelOutput.ReadObjectArguments(call);
                        failure = "context_failed";
                        var observation = await ObserveGardenAsync(CallId(call, turnId), arguments, ReadSceneAsync, ct);
                        failure = "generation_failed";
                        var next = request with
                        {
                            Instructions = baseInstructions + PropertyInstructions(profile, properties.Values) + "\n" +
                                ProfileText(profile, "sceneObservation") + ToolResultJson(observation)
                        };
                        return (next, BuildGardenTools(properties, inspect: false, models));
                    }

                    // The observer runs once per turn. Invalid calls can be regenerated,
                    // while the normal interpreter still validates the final output.
                    if (ReadClarification(response.Calls) is null) ReadModelProposal(response.Calls, properties);
                    return null;
                }
                catch (Exception ex) when (failure == "tool_rejected" &&
                    ex is JsonException or KeyNotFoundException or InvalidOperationException)
                {
                    var simple = response is not null && IsIncompletePropertyPlan(response.Calls);
                    var retry = request with
                    {
                        Instructions = simple
                            ? GardenRefinementInstructions(profile, properties.Values, nearby,
                                ProfileText(profile, "repairPropertyReply") + (pending is null ? "" :
                                    "\n" + ProfileText(profile, "pendingProposal") + pending.Arguments.GetRawText()), "nearbyScene")
                            : request.Instructions + "\n" + ProfileText(profile, "repairToolReply")
                    };
                    failure = "generation_failed";
                    return (retry, BuildGardenTools(properties, inspect: false, models, includePlan: !simple));
                }
            }
        }
        catch (Exception ex) when (!token.IsCancellationRequested &&
            ex is JSException or OperationCanceledException or HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return Failed();
        }

        GuardianTurnResult Failed() => GuardianTurnResult.Retry(
            "A IA local não conseguiu propor uma edição válida. Nenhuma alteração foi aplicada.", source)
            with { QualityOutcome = failure, NeedsClarification = awaitingClarification };

        async Task<JsonObject> ReadSceneAsync(JsonElement arguments, CancellationToken ct)
        {
            using var query = JsonContent.Create(new { name = InspectSceneTool, arguments });
            var scene = await SendAsync<JsonObject>(endpoint, HttpMethod.Post, GardenRoute + "/tools", query, 8, ct)
                ?? throw new JsonException("Missing scene observation.");
            if (scene.Remove("models", out var descriptions) && descriptions is JsonObject)
                AddProperties(JsonSerializer.SerializeToElement(descriptions), properties);
            return scene;
        }

        async Task<JsonObject?> ReadNearbySceneAsync()
        {
            try { return await ReadSceneAsync(JsonSerializer.SerializeToElement(new JsonObject()), token); }
            catch (Exception ex) when (!token.IsCancellationRequested &&
                ex is HttpRequestException or JsonException or OperationCanceledException)
            {
                // A failed background read must not prevent an ordinary conversation.
                return null;
            }
        }
    }

    private static string ReadToolReply(ModelTextDelta? output) =>
        output?.Text is { Length: > 0 } answer ? Limit(answer, 300) : "Nenhuma alteração foi aplicada no jardim.";

    private static GardenModelProposal? ReadModelProposal(IReadOnlyList<ModelToolCall> calls, IReadOnlyDictionary<string, GardenProperty> properties)
    {
        if (calls.Count == 0) return null;
        if (calls is not [var call]) throw new JsonException("Expected one garden tool call.");
        var name = call.Name;
        var args = GardenModelOutput.ReadObjectArguments(call);
        if (name == SetModelColorTool) return ReadColorProposal(args, properties);
        if (name is CreateModelTool or ReshapeModelTool) return ReadShapeProposal(name, args);
        if (name == SubmitGardenPlan)
        {
            var actions = args.GetProperty("actions");
            if (actions.ValueKind != JsonValueKind.Array)
                throw new JsonException("A garden plan must contain an action array.");
            if (actions.GetArrayLength() == 0) return null;
            if (actions.EnumerateArray().Any(action => !HasGardenActionArguments(action)))
                throw new JsonException("The plan contains an invalid or incomplete action.");
            return new(args.Clone(),
                $"Proponho {actions.GetArrayLength()} alterações no jardim. Quer aplicar?", IsPlan: true);
        }
        if (name != CustomizeModelTool) throw new JsonException("The requested garden tool is unavailable.");
        if (args.EnumerateObject().Any(p => p.Name is not ("property" or "operation" or "value" or "uid")))
            throw new JsonException("Unknown garden tool argument.");
        var id = args.GetProperty("property").GetString() ?? "";
        var operation = args.GetProperty("operation").GetString();
        if (operation is not ("set" or "add") || !properties.TryGetValue(id, out var property))
            throw new JsonException("The model does not declare that operation or parameter.");
        var value = args.GetProperty("value");
        var uid = args.TryGetProperty("uid", out var target) ? target.GetString() : null;
        if (args.TryGetProperty("uid", out _) && string.IsNullOrWhiteSpace(uid))
            throw new JsonException("An instance UID must not be empty.");
        return CreateModelProposal(property, operation, value, uid);
    }

    private static GardenModelProposal CreateModelProposal(GardenProperty property, string operation, JsonElement value, string? uid)
    {
        var display = DisplayValue(value, property.Unit, operation);
        var verb = operation == "set" ? "Definir" : "Somar";
        var arguments = new JsonObject
        {
            ["asset"] = property.Asset, ["parameter"] = property.Key, ["operation"] = operation,
            ["value"] = JsonNode.Parse(value.GetRawText()),
        };
        if (uid is not null) arguments["uid"] = uid;
        var scope = uid is null ? $"até duas instâncias de {property.Model}" : $"{property.Model} ({uid})";
        return new(JsonSerializer.SerializeToElement(arguments), $"{verb} {display} em {property.Label} de {scope}. Quer aplicar?") { Property = property };
    }

    private static string DisplayValue(JsonElement value, string? unit, string operation)
    {
        if (unit == "sRGB24" && operation == "set")
        {
            if (value.ValueKind == JsonValueKind.String && value.GetString() is { Length: 7 } color && color[0] == '#' &&
                color.AsSpan(1).ToArray().All(char.IsAsciiHexDigit))
                return color.ToUpperInvariant();
            if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var rgb) && rgb is >= 0 and <= 0xffffff)
                return $"#{rgb:X6}";
        }
        else if (unit != "sRGB24" && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number))
            return $"{number.ToString("G", CultureInfo.GetCultureInfo("pt-BR"))} {unit}";
        throw new JsonException("Invalid parameter value.");
    }

    internal async Task<GuardianTurnResult> ApplyGardenToolAsync(GardenModelProposal proposal, string engine, CancellationToken token)
    {
        var local = engine is "cpu" or "gpu";
        var source = local ? GeniusSource(engine) + " · Oficina do jardim" : "Oficina do jardim";
        return await SendGardenProposalAsync(proposal, source, token);
    }

    private async Task<GuardianTurnResult> SendGardenProposalAsync(GardenModelProposal proposal, string source,
        CancellationToken token)
    {
        try
        {
            var endpoint = await EndpointAsync(token);
            if (string.IsNullOrEmpty(endpoint.Token)) return GuardianTurnResult.Retry(OfflineGarden, source);
            if (proposal.RecoveryScope is { } scope && proposal.OperationId is { } turnId)
            {
                if (scope != GardenRecoveryScope(endpoint) ||
                    !await _genius.ChangeGardenRecoveryAsync(scope, turnId, "pending", "confirmed", token))
                    return GuardianTurnResult.Retry("Essa proposta já foi confirmada ou não está mais disponível.", source);
            }
            var command = new JsonObject();
            if (proposal.IsPlan)
                command["actions"] = JsonNode.Parse(proposal.Arguments.GetProperty("actions").GetRawText());
            else
            {
                command["name"] = proposal.ToolName;
                command["arguments"] = JsonNode.Parse(proposal.Arguments.GetRawText());
            }
            if (proposal.OperationId is { } operationId)
                command["operationId"] = operationId.ToString("D");
            using var request = JsonContent.Create(command);
            var result = await SendAsync<JsonElement>(endpoint, HttpMethod.Post,
                GardenRoute + (proposal.IsPlan ? "/edits" : "/tools"), request, proposal.IsShape ? 40 : 12, token);
            if (proposal.IsShape) assets.Raise();
            var outcome = await ReadGardenReceiptAsync(proposal, result, source, token);
            if (!outcome.KeepDraft)
                await TryUpdateGardenRecoveryAsync(proposal, "confirmed", "received", token);
            return outcome;
        }
        catch (WorkshopException ex) when (!token.IsCancellationRequested && ex.Code == "model_parameter_out_of_range")
        {
            await TryUpdateGardenRecoveryAsync(proposal, "confirmed", "dismissed", token);
            const string rejected = "A alteração ultrapassaria os limites do modelo. Nenhuma instância foi alterada.";
            var reply = proposal.CallId is { } callId && proposal.Property is { } property
                ? GardenReceiptReply(new ModelToolResult(callId, ModelToolOutcome.Rejected,
                    JsonSerializer.SerializeToElement(new { error = ex.Code })), property)
                : null;
            return GuardianTurnResult.Retry(reply ?? rejected, source);
        }
        catch (Exception ex) when (!token.IsCancellationRequested && ex is HttpRequestException or JSException or JsonException or OperationCanceledException)
        {
            return GuardianTurnResult.Retry("Não consegui confirmar o ajuste. Confira o cenário antes de tentar novamente.", source);
        }
    }
}
