using System.Text.Json.Nodes;
using Ultima.Models.Core;

namespace Ultima.Server;

sealed partial class GameWorld
{
    internal const string GardenRoute = "/v1/game/garden";
    static readonly string[] Plants = ["scenery.bush", "flora.flowers", "flora.mushroom", "flora.fern", "flora.pine", "scenery.grass2", .. BaseGardenPlants];
    static readonly string[] Decorations = ["prop.log", "prop.stump", "rock.boulder2", "prop.lantern", .. BaseGardenDecor];
    const int GardenActions = 24, GardenChanges = 96;
    const double GardenRadius = 40;

    static bool InGarden(double x, double z, double margin = 0) =>
        double.Hypot(x - NpcX, z - NpcZ) + margin <= GardenRadius;

    public JsonObject GardenCatalog() => new()
    {
        ["scope"] = new JsonObject { ["x"] = NpcX, ["z"] = NpcZ, ["radius"] = GardenRadius },
        ["limits"] = new JsonObject { ["actions"] = GardenActions, ["changes"] = GardenChanges },
        ["families"] = new JsonObject
        {
            ["terrain"] = new JsonObject { ["route"] = GardenRoute + "/terrain", ["actions"] = J.StrArr(["paint", "sculpt", "path"]), ["materials"] = J.StrArr(PaintMaterials) },
            ["plants"] = new JsonObject { ["route"] = GardenRoute + "/plants", ["actions"] = J.StrArr(["place", "remove", "customize"]), ["assets"] = J.StrArr(Plants) },
            ["decor"] = new JsonObject { ["route"] = GardenRoute + "/decor", ["actions"] = J.StrArr(["place", "remove", "customize", .. LanternPlacementModel.PowerActions]), ["assets"] = J.StrArr(Decorations) },
        },
        ["models"] = ModelCatalog(),
        ["assetCatalog"] = "/v1/assets",
        ["edits"] = GardenRoute + "/edits",
        ["dialog"] = GardenRoute + "/dialog",
        ["tools"] = GardenRoute + "/tools",
    };

    string GardenInstructions() => """
        Converse em português como a Guardiã. Planeje apenas mudanças pedidas pelo jogador.
        Coordenadas absolutas em metros; a Guardiã está em (0,-14), com z positivo rumo à clareira.
        Use o catálogo e as observações do cenário. O terreno inclui o caminho principal existente,
        amostras da superfície atual e edições já aplicadas. As coordenadas y são alturas em metros
        e slope é a variação de altura por metro. Use mainPath.points e seus pontos laterais para
        posicionar objetos ao longo do caminho sem bloquear o centro. Considere os objetos já
        colocados e evite pontos de água ou muito inclinados. Se o jogador disser “alguns”,
        escolha uma quantidade pequena e descreva-a na proposta. Para alvo incerto, pergunte.
        Use ações do catálogo, sem código, URLs ou comandos externos. O jogo confirma a aplicação.
        Respeite a quantidade pedida. Cada novo objeto requer uma ação place. Para um único
        objeto ou ajuste, retorne apenas a ação correspondente. Descreva o plano como proposta.
        Formatos de ações e campos:
        - place: asset, x, z; opcionais scale, rot, parameters.
        - customize: uid, parameters. Omitir preserva as outras propriedades.
        - turn_on e turn_off: uid da luminária, sem parameters. Acender, ligar,
          apagar ou desligar uma luminária opera o interruptor e preserva a instalação.
        - remove: uid do objeto colocado. Reserve para pedidos explícitos de retirar
          o objeto do jardim ou desfazer sua instalação. Plantas nativas não têm uid.
        - paint: mat, x, z, r. sculpt: x, z, r, dh. path: mat, r, points (objetos com x e z).
        Use os parâmetros declarados pelo modelo e respeite suas unidades e limites.
        Para a potência de uma luminária use só lightLumens, em lúmens. lightIntensity é
        legado, não é um segundo ajuste de potência. Para aumento sem valor definido,
        proponha um pequeno aumento sobre o valor observado. Preserve cor, altura e escala.
        activationDistance é a distância horizontal em metros. Zero deixa a luminária em modo
        manual. Acima de zero, turn_on habilita o sensor, que acende quando um jogador entra
        no raio e apaga quando todos saem. turn_off apaga e desabilita o sensor nos dois modos.
        Para mudar a distância use customize. Para acender ou apagar use turn_on ou turn_off.
        Catálogo:
        """ + "\n" + GardenCatalog().ToJsonString(J.Opts)
        + "\nModelos recentes da Oficina: " + J.StrArr(ImportedAssetIds?.Invoke().TakeLast(16) ?? []).ToJsonString(J.Opts);

    string GardenPrompt(Character player)
    {
        var scene = InspectGardenScene(player, new JsonObject { ["radius"] = GardenRadius }).Item2;
        scene.Remove("models");
        return GardenInstructions() +
            "\nNo submit_garden_plan, inclua reply e actions. Para conversa, deixe actions vazio." +
            "\nObservação do cenário: " + scene.ToJsonString(J.Opts);
    }

    public (int, JsonObject) GardenContext(string? token)
    {
        lock (_lock)
        {
            if (Session(token) is not { } player) return (401, J.Err("invalid_token"));
            return (200, new JsonObject { ["prompt"] = GardenPrompt(player), ["toolInstructions"] = GardenInstructions(),
                ["toolCallsRequired"] = true, ["toolProposalsSupported"] = true, ["toolOperationReceiptsSupported"] = true });
        }
    }

    public async Task<(int, JsonObject)> GardenDialogAsync(string? token, JsonObject data, string ip, CancellationToken cancellation)
    {
        var text = J.Clean(data["message"], NpcChat.MaxMsg);
        if (text.Length == 0) return (400, J.Err("message_required"));
        var preview = data["preview"] is JsonValue previewValue &&
            previewValue.TryGetValue<bool>(out var requested) && requested;
        // Building a model needs the player's confirmation, so it is offered only to clients that show previews.
        var editable = preview ? EditableModels?.Invoke() : null;
        string prompt, id;
        lock (_lock)
        {
            var ch = Session(token);
            if (ch is null) return (401, J.Err("invalid_token"));
            if (Dist(ch, NpcX, NpcZ) > TalkRadius) return (409, J.Err("guardian_out_of_reach"));
            ch.Last = J.Now;
            prompt = GardenPrompt(ch);
            if (editable is not null) prompt = ModelPrompt(editable) + "\n" + prompt;
            id = ch.Id;
        }
        var externalHistory = data["externalHistory"] is JsonValue owner && owner.TryGetValue<bool>(out var external) && external;
        var (status, plan) = await _chat.GardenReplyAsync(id, ip, prompt, text, cancellation, externalHistory, editable is not null);
        for (var attempt = 0; ; attempt++)
        {
            if (status != 200 || plan is null) return (status, plan ?? J.Err("ai_unavailable"));
            cancellation.ThrowIfCancellationRequested();
            var reply = J.Clean(plan["reply"], 340);
            if (plan["actions"] is not JsonArray actions || reply.Length == 0) return (422, J.Err("invalid_ai_response"));
            if (plan["model"] is JsonObject { Count: > 0 } model)
            {
                var error = editable is null || CheckModel is null ? "model_workshop_unavailable"
                    : actions.Count > 0 ? "model_requires_empty_actions" : CheckModel(model);
                if (error is null)
                {
                    if (!externalHistory) _chat.RememberGardenReply(id, text, "Proposta aguardando confirmação: " + reply);
                    return (200, new JsonObject { ["reply"] = reply, ["source"] = "llm", ["applied"] = 0, ["model"] = model.DeepClone() });
                }
                if (editable is null || attempt != 0) return (422, J.Err("invalid_ai_response"));
                (status, plan) = await _chat.GardenReplyAsync(id, ip, prompt + "\nO jogo rejeitou a proposta anterior: " + error +
                    ". Refaça o pedido original respeitando o formato de model.", text, cancellation, externalHistory, true);
                continue;
            }
            if (actions.Count == 0)
            {
                if (!externalHistory) _chat.RememberGardenReply(id, text, reply);
                return (200, new JsonObject { ["reply"] = reply, ["source"] = "llm", ["applied"] = 0 });
            }

            var (editStatus, result) = GardenEdit(token, actions, requireGuardian: true, previewOnly: preview);
            if (preview && editStatus == 400)
            {
                if (attempt != 0) return (422, J.Err("invalid_ai_response"));
                var repair = "\nO jogo rejeitou a proposta anterior: " + result.ToJsonString(J.Opts) +
                    ". Refaça o pedido original. Use apenas instâncias do tipo solicitado e parâmetros do contrato de cada modelo.";
                (status, plan) = await _chat.GardenReplyAsync(id, ip, prompt + repair, text, cancellation, externalHistory, editable is not null);
                continue;
            }
            if (editStatus != 200) return (editStatus, result);
            if (!externalHistory)
                _chat.RememberGardenReply(id, text, (preview ? "Proposta aguardando confirmação: " : "Aplicado: ") + reply);
            result["reply"] = reply;
            result["source"] = "llm";
            return (200, result);
        }
    }

    public (int, JsonObject) GardenEdit(string? token, JsonNode? body, bool requireGuardian = false,
        string? family = null, bool previewOnly = false)
    {
        lock (_lock)
        {
            var ch = Session(token);
            if (ch is null) return (401, J.Err("invalid_token"));
            if (requireGuardian && Dist(ch, NpcX, NpcZ) > TalkRadius) return (409, J.Err("guardian_out_of_reach"));
            var now = J.Now;
            if (!previewOnly)
            {
                if (!CmdAllowed(ch, now)) return (429, J.Err("rate_limited"));
                ch.Last = now;
            }
            if (body is not JsonArray input || input.Count is 0 or > GardenActions) return (400, J.Err("invalid_actions"));
            List<JsonObject> changes = [];
            var touched = new HashSet<string>(StringComparer.Ordinal);
            foreach (var node in input)
            {
                if (node is not JsonObject action) return (400, J.Err("invalid_action"));
                var error = PlanGardenAction(action, changes, touched, family);
                if (error is not null)
                {
                    var rejection = new JsonObject { ["error"] = error, ["action"] = J.Str(action["action"]) };
                    if (previewOnly && _placements.FirstOrDefault(p => p.Uid == J.Str(action["uid"])) is { } placement)
                    {
                        rejection["asset"] = placement.AssetId;
                        rejection["uid"] = placement.Uid;
                    }
                    return (400, rejection);
                }
                if (changes.Count > GardenChanges) return (400, J.Err("too_many_garden_changes"));
            }
            if (_edits.Count + changes.Count(IsGardenSurface) > MaxSurfaceEdits) return (507, J.Err("too_many_surface_edits"));
            if (_placements.Count + changes.Count(op => J.Str(op["kind"]) == "place") - changes.Count(op => J.Str(op["kind"]) == "remove") > MaxPlacements)
                return (507, J.Err("too_many_placements"));

            if (previewOnly) return (200, new JsonObject { ["actions"] = input.DeepClone() });

            var rev = RecordGardenChanges(ch, changes, now);
            return (200, new JsonObject { ["ok"] = true, ["applied"] = changes.Count, ["revision"] = rev,
                ["operations"] = J.Arr(changes.Select(op => op.DeepClone())), ["map"] = MapPublic() });
        }
    }

    long RecordGardenChanges(Character ch, IReadOnlyList<JsonObject> changes, double now)
    {
        var edit = "e" + J.Hex(12);
        var rev = _revision;
        foreach (var op in changes)
        {
            op["by"] = ch.Name;
            op["at"] = J.R(now, 3);
            op["rev"] = ++rev;
            if (IsGardenSurface(op))
            {
                op["edit"] = edit;
                op["owner"] = ch.EditOwner;
            }
        }
        _store.Append("garden_batch", new JsonObject { ["rev"] = rev, ["changes"] = J.Arr(changes.Select(op => op.DeepClone())) });
        foreach (var op in changes)
        {
            if (IsGardenSurface(op)) _edits.Add(op);
            else if (J.Str(op["kind"]) == "place") _placements.Add(Placement.FromJson(op));
            else if (J.Str(op["kind"]) == "customize") Placement.UpdateParameters(_placements, op);
            else _placements.RemoveAll(p => p.Uid == J.Str(op["uid"]));
        }
        _revision = rev;
        foreach (var op in changes) EmitSurfaceEdit(op);
        return rev;
    }

    static bool IsGardenSurface(JsonObject op) => J.Str(op["kind"]) is "paint" or "sculpt";

    string? PlanGardenAction(JsonObject action, List<JsonObject> changes, HashSet<string> touched, string? family)
    {
        var kind = J.Str(action["action"]);
        var asset = J.Str(action["asset"]);
        var powerAction = kind is LanternPlacementModel.TurnOn or LanternPlacementModel.TurnOff;
        if (powerAction || kind is "remove" or "customize")
        {
            var uid = J.Str(action["uid"]);
            var placement = _placements.FirstOrDefault(p => p.Uid == uid);
            if (placement is null || !InGarden(placement.X, placement.Z) || !touched.Add(uid)) return "invalid_placement";
            if (family is not null && family != GardenFamily(placement.AssetId)) return "wrong_family";
            var input = action["parameters"];
            if (powerAction)
            {
                if (PlacementContract(placement.AssetId) is not LanternPlacementModel || action.ContainsKey("parameters"))
                    return "invalid_model_action";
                input = new JsonObject { [LanternPlacementModel.LightEnabled.Key] = kind == LanternPlacementModel.TurnOn ? 1d : 0d };
            }
            var change = new JsonObject { ["kind"] = powerAction ? "customize" : kind, ["uid"] = uid };
            if (powerAction || kind == "customize")
            {
                if (ReadGardenParameters(placement.AssetId, input, placement.Parameters) is not { } parameters)
                    return "invalid_model_parameters";
                change["parameters"] = parameters;
            }
            changes.Add(change);
            return null;
        }
        if (kind == "place")
        {
            if (family is not null && family != GardenFamily(asset)) return "wrong_family";
            if (!AssetAllowed(asset)) return "unknown_asset";
            if (!GardenPoint(action, out var x, out var z) || !InGarden(x, z)) return "outside_garden";
            if (!OptionalNumber(action, "rot", 0, -2 * Math.PI, 2 * Math.PI, out var rot) ||
                !OptionalNumber(action, "scale", 1, .05, 8, out var scale)) return "invalid_transform";
            var change = new JsonObject { ["kind"] = kind, ["uid"] = "p" + J.Hex(8), ["asset"] = asset,
                ["x"] = J.R(x, 3), ["z"] = J.R(z, 3), ["rot"] = J.R(rot, 3), ["scale"] = J.R(scale, 3) };
            if (action.ContainsKey("parameters"))
            {
                if (ReadGardenParameters(asset, action["parameters"], null) is not { } parameters)
                    return "invalid_model_parameters";
                change["parameters"] = parameters;
            }
            changes.Add(change);
            return null;
        }
        if (family is not null and not "terrain") return "wrong_family";
        if (kind is not ("paint" or "sculpt" or "path")) return "unknown_action";
        if (!OptionalNumber(action, "r", 2, .5, 8, out var r)) return "invalid_radius";
        var mat = J.Str(action["mat"]);
        if (kind != "sculpt" && !PaintMaterials.Contains(mat)) return "invalid_material";
        if (kind == "path") return AddPath(action["points"], r, mat, changes);
        if (!GardenPoint(action, out var px, out var pz) || !InGarden(px, pz, r)) return "outside_garden";
        if (kind == "paint") changes.Add(GardenPaint(px, pz, r, mat));
        else
        {
            if (!OptionalNumber(action, "dh", 0, -2, 2, out var dh) || Math.Abs(dh) < .001) return "invalid_height";
            changes.Add(new JsonObject { ["kind"] = kind, ["x"] = J.R(px, 3), ["z"] = J.R(pz, 3), ["r"] = J.R(r, 2), ["dh"] = J.R(dh, 3) });
        }
        return null;
    }

    static string GardenFamily(string asset) => Plants.Contains(asset) ? "plants" : "decor";

    static string? AddPath(JsonNode? node, double radius, string material, List<JsonObject> changes)
    {
        if (node is not JsonArray { Count: >= 2 and <= 16 } points) return "invalid_path";
        double previousX = 0, previousZ = 0;
        for (var i = 0; i < points.Count; i++)
        {
            if (points[i] is not JsonObject point || !GardenPoint(point, out var x, out var z) || !InGarden(x, z, radius))
                return "outside_garden";
            if (i == 0) changes.Add(GardenPaint(x, z, radius, material));
            else
            {
                var count = (int)Math.Ceiling(double.Hypot(x - previousX, z - previousZ) / radius);
                if (changes.Count + count > GardenChanges) return "too_many_garden_changes";
                for (var j = 1; j <= count; j++)
                    changes.Add(GardenPaint(previousX + (x - previousX) * j / count,
                        previousZ + (z - previousZ) * j / count, radius, material));
            }
            (previousX, previousZ) = (x, z);
        }
        return null;
    }

    static JsonObject GardenPaint(double x, double z, double r, string mat) => new()
    { ["kind"] = "paint", ["x"] = J.R(x, 3), ["z"] = J.R(z, 3), ["r"] = J.R(r, 2), ["mat"] = mat };

    static bool GardenPoint(JsonObject data, out double x, out double z) =>
        J.TryFloat(data["x"], out x) & J.TryFloat(data["z"], out z);

    static bool OptionalNumber(JsonObject data, string key, double fallback, double min, double max, out double number)
    {
        number = fallback;
        return !data.ContainsKey(key) || J.TryFloat(data[key], out number) && number >= min && number <= max;
    }
}
