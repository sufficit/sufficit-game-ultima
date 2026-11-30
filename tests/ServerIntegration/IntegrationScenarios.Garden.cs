using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Kit;

internal static partial class IntegrationScenarios
{
    // ---------- cenário: famílias, escopo, lote atômico, diálogo da Guardiã e replay ----------

    internal static async Task Garden(Harness h, string root)
    {
        using var provider = new Provider();
        var dir = h.TempDir();
        var glb = File.ReadAllBytes(Path.Combine(root, "assets/glb/prop.stump.glb"));
        var approved = Convert.ToHexString(SHA256.HashData(glb)).ToLowerInvariant();
        var settings = new Dictionary<string, string?>(provider.Settings) { ["ULTIMA_UPLOAD_SHA256_ALLOWLIST"] = approved };
        const string garden = "/v1/game/garden";
        const string command = "/v1/game/command";
        JsonObject final = new();
        using (var s = await h.Boot(dir, settings))
        {
            var url = s.Url;
            var catalog = await h.Json(url, garden);
            var families = Obj(catalog["families"]);
            Check(families.Select(pair => pair.Key).Order(StringComparer.Ordinal).SequenceEqual(["decor", "plants", "terrain"]), "famílias do jardim", families);
            Check(Str(Obj(Obj(Obj(Obj(catalog["models"])["*"])["parameters"])["scaleY"])["inherits"]) == "scale",
                "scaleY herda de scale", catalog["models"]);
            Check(Arr(Obj(families["plants"])["actions"]).Any(action => Str(action) == "customize"), "plants aceita customize", families["plants"]);
            Check(Num(Obj(Obj(Obj(Obj(catalog["models"])["prop.lantern"])["parameters"])["poleHeight"])["default"]) == 1.4,
                "poleHeight padrão da luminária", catalog["models"]);

            var session = await h.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Jardineiro" });
            var token = Str(session["token"]);
            var observer = await h.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Observador" });
            var initial = await h.Json(url, "/v1/game/map");
            var place = new JsonObject { ["action"] = "place", ["asset"] = "prop.lantern", ["x"] = 2, ["z"] = -12 };
            Check(Str((await h.Json(url, garden + "/edits", new JsonObject { ["actions"] = new JsonArray(place.DeepClone()) }, expect: 401))["error"]) == "invalid_token",
                "edição sem sessão recusada");
            Check(Str((await h.Json(url, garden + "/plants", new JsonObject { ["actions"] = new JsonArray(place.DeepClone()) }, token, 400))["error"]) == "wrong_family",
                "decor não entra por plants");
            Check(Str((await h.Json(url, garden + "/edits", new JsonObject
            {
                ["actions"] = new JsonArray(place.DeepClone(), new JsonObject { ["action"] = "place", ["asset"] = "prop.lantern", ["x"] = 70, ["z"] = -12 }),
            }, token, 400))["error"]) == "outside_garden", "fora do jardim recusado");
            Check(Same(Owned(await h.Json(url, "/v1/game/map")), Owned(initial)), "recusas não alteram o mapa");
            Check(Str((await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "Trilha" }, token, 409))["error"]) == "guardian_out_of_reach",
                "Guardiã longe");
            await h.Json(url, command, new JsonObject { ["action"] = "pose", ["x"] = 0, ["z"] = -12 }, token);
            Check(Str((await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "só texto" }, token, 422))["error"]) == "invalid_ai_response",
                "plain text cannot act as a hosted tool call");
            Check(Str((await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "resposta ruim" }, token, 422))["error"]) == "invalid_ai_response",
                "resposta inválida da IA");
            Check(Str((await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "provedor fora" }, token, 503))["error"]) == "ai_unavailable",
                "provedor fora");
            Check(Same(Owned(await h.Json(url, "/v1/game/map")), Owned(initial)), "falhas da IA preservam o mundo");

            var contextual = await h.Json(url, garden + "/context", token: token);
            Check(contextual["toolProposalsSupported"]?.GetValue<bool>() == true, "Hosted proposal capability is declared.");
            var preview = await h.Json(url, garden + "/dialog",
                new JsonObject { ["message"] = "Prévia do jardim", ["preview"] = true }, token);
            Check(Arr(preview["actions"]).Count == 3, "Hosted preview returns structured actions.", preview);
            Check(Same(Owned(await h.Json(url, "/v1/game/map")), Owned(initial)), "Hosted preview leaves the world untouched.");

            var edited = await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "Luminária, flores e trilha" }, token);
            Check(Str(edited["source"]) == "llm" && Num(edited["applied"]) == 7, "plano do provedor aplicado", edited);
            Check(Same(Owned(Obj(edited["map"])), Owned(await h.Json(url, "/v1/game/map"))), "mapa do diálogo igual ao mapa público");
            var events = await h.Json(url, $"/v1/game/events?since={(long)Num(observer["eventsFrom"])}&wait=0", token: Str(observer["token"]));
            Check(Arr(events["events"]).Select(Obj).Any(e => Str(e["type"]) == "world_edited" && Num(e["revision"]) == Num(edited["revision"])),
                "observador recebeu a edição", events["events"]);
            Check(Num((await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "e o que eu pedi?" }, token))["applied"]) == 0,
                "histórico mantém o pedido anterior");
            var external = new JsonObject { ["message"] = "histórico gerenciado pelo Genius", ["externalHistory"] = true, ["preview"] = true };
            Check(Num((await h.Json(url, garden + "/dialog", external, token))["applied"]) == 0,
                "A Genius-owned turn bypasses the legacy hosted transcript.");

            var flower = Arr(edited["operations"]).Select(Obj).First(op => Str(op["asset"]) == "flora.flowers");
            var replaced = await h.Json(url, garden + "/plants", new JsonObject
            {
                ["actions"] = new JsonArray(
                    new JsonObject { ["action"] = "remove", ["uid"] = flower["uid"]!.DeepClone() },
                    new JsonObject { ["action"] = "place", ["asset"] = "flora.fern", ["x"] = flower["x"]!.DeepClone(), ["z"] = flower["z"]!.DeepClone() }),
            }, token);
            Check(Num(replaced["applied"]) == 2, "troca da flor pela samambaia", replaced);
            var before = await h.Json(url, "/v1/game/map");
            var planted = Arr(Owned(before)["placements"]).Select(Obj).ToList();
            Check(planted.Select(p => Str(p["asset"])).Order(StringComparer.Ordinal).SequenceEqual(["flora.fern", "prop.lantern"]), "colocações do jardim", planted);
            var lamp = planted.First(p => Str(p["asset"]) == "prop.lantern");
            var custom = new JsonObject { ["action"] = "customize", ["uid"] = lamp["uid"]!.DeepClone(), ["parameters"] = new JsonObject { ["lightIntensity"] = 1.2 } };
            var bad = new JsonObject { ["action"] = "customize", ["uid"] = lamp["uid"]!.DeepClone(), ["parameters"] = new JsonObject { ["poleHeight"] = 12 } };
            var missing = (JsonObject)bad.DeepClone();
            missing["uid"] = "missing";
            Check(Str((await h.Json(url, garden + "/decor", new JsonObject { ["actions"] = new JsonArray(custom, missing) }, token, 400))["error"]) == "invalid_placement",
                "uid inexistente");
            Check(Str((await h.Json(url, garden + "/decor", new JsonObject { ["actions"] = new JsonArray(bad.DeepClone()) }, token, 400))["error"]) == "invalid_model_parameters",
                "parâmetro fora da faixa");
            Check(Same(Owned(await h.Json(url, "/v1/game/map")), Owned(before)), "parâmetros inválidos não alteram o mapa");

            var taller = (JsonObject)place.DeepClone();
            taller["x"] = -2;
            taller["parameters"] = new JsonObject { ["poleHeight"] = 2.4 };
            var made = await h.Json(url, garden + "/decor", new JsonObject { ["actions"] = new JsonArray(taller) }, token);
            var newLamp = Obj(Arr(made["operations"])[0]);
            await h.Json(url, garden + "/decor", new JsonObject
            {
                ["actions"] = new JsonArray(new JsonObject
                {
                    ["action"] = "customize", ["uid"] = newLamp["uid"]!.DeepClone(), ["parameters"] = new JsonObject { ["lightIntensity"] = 1.2 },
                }),
            }, token);
            var adjusted = await GardenModelIntegration.UpdateAsync(h, url, token, "prop.lantern", "poleHeight", "add", 0.6);
            Check(Num(adjusted["applied"]) == 2, "The generic tool adjusts both lanterns.", adjusted);
            final = await h.Json(url, "/v1/game/map");
            var lamps = new[] { lamp["uid"], newLamp["uid"] }.Select(uid => Arr(Owned(final)["placements"]).Select(Obj).First(p => Same(p["uid"], uid))).ToArray();
            Check(Same(lamps[0]["x"], lamp["x"]) && Same(lamps[0]["z"], lamp["z"]), "posição da luminária preservada", lamps[0]);
            Check(Same(lamps[0]["parameters"], new JsonObject { ["poleHeight"] = 2 }) &&
                  Same(lamps[1]["parameters"], new JsonObject { ["poleHeight"] = 3, ["lightIntensity"] = 1.2 }), "parâmetros ajustados", lamps);
            events = await h.Json(url, $"/v1/game/events?since={(long)Num(observer["eventsFrom"])}&wait=0", token: Str(observer["token"]));
            Check(Arr(events["events"]).Select(Obj).Any(e => Str(e["type"]) == "world_edited" && Num(e["revision"]) == Num(final["revision"])),
                "observador recebeu o ajuste", events["events"]);
            await GardenModelIntegration.VerifyAsync(h, url, token, lamps);
            var fern = Arr(Owned(final)["placements"]).Select(Obj).First(p => Str(p["asset"]) == "flora.fern");
            await h.Json(url, garden + "/plants", new JsonObject
            {
                ["actions"] = new JsonArray(new JsonObject
                {
                    ["action"] = "customize", ["uid"] = fern["uid"]!.DeepClone(), ["parameters"] = new JsonObject { ["poleHeight"] = 2 },
                }),
            }, token, 400);
            var scaled = Obj((await h.Json(url, garden + "/plants", new JsonObject
            {
                ["actions"] = new JsonArray(new JsonObject
                {
                    ["action"] = "customize", ["uid"] = fern["uid"]!.DeepClone(), ["parameters"] = new JsonObject { ["scaleY"] = 2, ["rotationY"] = 1.57 },
                }),
            }, token))["map"]);
            var updated = Arr(Owned(scaled)["placements"]).Select(Obj).First(p => Same(p["uid"], fern["uid"]));
            var expected = (JsonObject)fern.DeepClone();
            expected["parameters"] = new JsonObject { ["scaleY"] = 2, ["rotationY"] = 1.57 };
            Check(Same(updated, expected), "samambaia escalada", updated);

            var imported = Str(Obj((await h.Binary(url, "/v1/assets/upload?name=tronco", glb, token))["asset"])["id"]);
            Check(Str((await h.Json(url, garden + "/context", token: token))["prompt"]).Contains(imported, StringComparison.Ordinal), "modelo importado entra no contexto");
            var placedTrunk = await h.Json(url, garden + "/decor", new JsonObject
            {
                ["actions"] = new JsonArray(new JsonObject
                {
                    ["action"] = "place", ["asset"] = imported, ["x"] = 6, ["z"] = -12, ["scale"] = 1.25,
                    ["parameters"] = new JsonObject { ["scaleX"] = 0.8, ["scaleZ"] = 1.6 },
                }),
            }, token);
            var trunkUid = Obj(Arr(placedTrunk["operations"])[0])["uid"];
            final = Obj((await h.Json(url, garden + "/decor", new JsonObject
            {
                ["actions"] = new JsonArray(new JsonObject
                {
                    ["action"] = "customize", ["uid"] = trunkUid!.DeepClone(), ["parameters"] = new JsonObject { ["scaleY"] = 2.25 },
                }),
            }, token))["map"]);
            var variant = Arr(Owned(final)["placements"]).Select(Obj).First(p => Same(p["uid"], trunkUid));
            Check(Num(variant["scale"]) == 1.25 && Same(variant["parameters"], new JsonObject { ["scaleX"] = 0.8, ["scaleY"] = 2.25, ["scaleZ"] = 1.6 }),
                "variante do modelo importado", variant);
            await GardenTerrainIntegration.VerifyAsync(h, url, token);
            final = await h.Json(url, "/v1/game/map");
        }

        using (var s = await h.Boot(dir, new Dictionary<string, string?> { ["NPC_SERVER_AI"] = "off" }))
        {
            var url = s.Url;
            Check(Same(Owned(await h.Json(url, "/v1/game/map")), Owned(final)), "replay do jardim");
            var token = Str((await h.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Jardineiro" }))["token"]);
            await h.Json(url, command, new JsonObject { ["action"] = "pose", ["x"] = 0, ["z"] = -12 }, token);
            Check(Str((await h.Json(url, garden + "/dialog", new JsonObject { ["message"] = "adicione flores" }, token, 503))["error"]) == "ai_unavailable",
                "IA do servidor desligada");
            Check(Same(Owned(await h.Json(url, "/v1/game/map")), Owned(final)), "mapa preservado sem IA");
        }
        Check(provider.Failures.Length == 0, "provedor de IA", provider.Failures);
    }

    // ---------- cenário: relatos de diagnóstico (persistência, campos permitidos e limites) ----------

    internal static async Task Diagnostics(Harness h, string root)
    {
        var dir = h.TempDir();
        using var s = await h.Boot(dir);
        var url = s.Url;
        const string route = "/v1/diagnostics/reports";
        var report = new JsonObject
        {
            ["build"] = "aabbccdd", ["playerUuid"] = Guid.NewGuid().ToString("D"), ["description"] = "GPU indisponível", ["renderer"] = "WebGL2",
            ["gpu"] = new JsonObject { ["state"] = "unsupported", ["progress"] = 0 },
            ["cpu"] = new JsonObject { ["state"] = "ready", ["model"] = "Gemma 3 270M", ["progress"] = 1 },
            ["token"] = "segredo-fictício",
            ["messages"] = new JsonArray("conversa fictícia"),
        };
        await h.Json(url, route, new JsonObject { ["build"] = "invalid" }, expect: 400);
        await h.Json(url, route, new JsonObject { ["build"] = "dev", ["description"] = new string('x', 5000) }, expect: 413);
        await h.Json(url, route, new JsonObject { ["build"] = "dev", ["playerUuid"] = "invalid" }, expect: 400);
        var receipt = await h.Json(url, route, report, expect: 201);
        var log = Path.Combine(dir, "diagnostic-reports.jsonl");
        var saved = Obj(JsonNode.Parse(File.ReadAllText(log)));
        Check(Str(saved["id"]) == Str(receipt["id"]) && Str(saved["id"]).Length == 32, "relato persistido com o id do recibo", saved);
        Check(Str(saved["description"]) == Str(report["description"]) && Str(Obj(saved["cpu"])["state"]) == "ready", "descrição e estado da IA salvos", saved);
        Check(Same(saved["playerUuid"], report["playerUuid"]), "The diagnostic retains the player UUID.");
        Check(!saved.ContainsKey("token") && !saved.ContainsKey("messages"), "token e mensagens ficam fora do relato", saved);
        await h.Json(url, route, expect: 404);   // GET: só existe o POST
        for (var i = 0; i < 7; i++) await h.Json(url, route, report, expect: 201);
        await h.Json(url, route, report, expect: 429);
        var lines = File.ReadLines(log).Count();
        Check(lines == 8, "oito relatos no limite por minuto", lines);
    }
}
