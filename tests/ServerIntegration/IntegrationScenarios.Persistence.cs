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
    // ---------- cenário: persistência do mundo (migração legada, undo, replay) ----------

    internal static async Task World(Harness h, string root)
    {
        var dir = h.TempDir();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        var legacy = new JsonObject
        {
            ["revision"] = 17,
            ["tiles"] = new JsonObject
            {
                ["1,1"] = new JsonObject { ["type"] = "rock", ["by"] = "legado", ["at"] = now, ["rev"] = 17 },
            },
            ["jobs"] = new JsonArray(new JsonObject
            {
                ["id"] = "jlegacy", ["type"] = "dig", ["cell"] = "2,2", ["cx"] = 2, ["cz"] = 2, ["owner"] = "legacy",
                ["ownerName"] = "legado", ["startedAt"] = now - 7, ["doneAt"] = now + 23,
            }),
        };
        File.WriteAllText(Path.Combine(dir, "map.json"), legacy.ToJsonString());

        JsonObject initial, final, paint, tunnel, tile;
        List<JsonObject> ops;
        using (var s = await h.Boot(dir))
        {
            var url = s.Url;
            initial = await h.Json(url, "/v1/game/map");
            Check(Same(initial["tiles"], legacy["tiles"]), "tiles legados", initial["tiles"]);
            var resumed = Obj(Arr(initial["jobs"])[0]);
            Check(Str(resumed["id"]) == "jlegacy" && Num(resumed["progress"]) > 0.20, "job legado retomado", resumed);
            Check(File.Exists(Path.Combine(dir, "map.json.migrated")) && File.Exists(Path.Combine(dir, "world/world.snapshot.json")),
                "mapa legado migrado");

            var alice = await h.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Alice" });
            var bob = await h.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Bob" });
            var (a, b) = (Str(alice["token"]), Str(bob["token"]));
            const string command = "/v1/game/command";
            // Both occupied chunks must finish crystallizing before the test captures the map.
            // Their edits have no owner, and replay must keep them free of journal sequence numbers.
            await h.Json(url, command, new JsonObject { ["action"] = "pose", ["x"] = 0, ["z"] = -12 }, a);
            bool ready = false;
            for (var attempt = 0; attempt < 50; attempt++)
            {
                var map = await h.Json(url, "/v1/game/map");
                var chunks = Arr(map["edits"]).Select(Obj).Select(op => Str(op["chk"])).ToHashSet();
                if (ready = chunks.Contains("0,-1") && chunks.Contains("0,0")) break;
                await Task.Delay(100);
            }
            Require(ready, "The garden and spawn chunks must crystallize before comparing revisions.");
            tile = await h.Json(url, "/v1/game/map/edits", new JsonObject
            {
                ["edits"] = new JsonArray(new JsonObject { ["cx"] = 3, ["cz"] = 3, ["type"] = "path" }),
            }, a);
            var sculpt = await h.Json(url, command, new JsonObject { ["action"] = "sculpt", ["x"] = 7, ["z"] = 7, ["r"] = 2, ["dh"] = 1 }, a);
            paint = await h.Json(url, command, new JsonObject { ["action"] = "paint", ["x"] = 7, ["z"] = 7, ["r"] = 2, ["mat"] = "water" }, b);
            var passage = await h.Json(url, command, new JsonObject { ["action"] = "passage", ["x1"] = 4, ["z1"] = 5, ["x2"] = 9, ["z2"] = 5, ["r"] = 2 }, a);
            var carves = await h.Json(url, command, new JsonObject { ["action"] = "carve", ["x"] = 10, ["z"] = 5, ["r"] = 2, ["y0"] = -3 }, a);
            foreach (var batch in new[] { sculpt, passage, carves })
            {
                var undo = new JsonObject { ["action"] = "undo_surface", ["edit"] = batch["edit"]!.DeepClone() };
                Check(Str((await h.Json(url, command, undo, b, 404))["error"]) == "edit_not_found", "undo de edição alheia recusado");
                Check(Flag((await h.Json(url, command, undo, a))["ok"]), "undo do dono", batch);
                await h.Json(url, command, undo, a, 404);
            }

            var points = new JsonArray(
                new JsonObject { ["x"] = 0, ["y"] = 0, ["z"] = 4 },
                new JsonObject { ["x"] = 4, ["y"] = 0.5, ["z"] = 10 },
                new JsonObject { ["x"] = 10, ["y"] = 0.4, ["z"] = 18 });
            var corridor = new JsonObject { ["action"] = "tunnel", ["points"] = points, ["r"] = 2.4 };
            var invalid = await h.Json(url, command, new JsonObject
            {
                ["action"] = "tunnel", ["points"] = new JsonArray(points[0]!.DeepClone(), points[1]!.DeepClone()),
            }, a, 400);
            Check(Str(invalid["error"]) == "tunnel_path_3_to_8", "corredor precisa de 3 a 8 pontos", invalid);
            var removed = await h.Json(url, command, corridor, a);
            await h.Json(url, command, new JsonObject { ["action"] = "undo_surface", ["edit"] = removed["edit"]!.DeepClone() }, a);
            tunnel = await h.Json(url, command, corridor, b);

            await RelocationIntegration.VerifyAsync(h, url, a, b);

            final = await h.Json(url, "/v1/game/map");
            Check(Flag(final["volumeTunnels"]), "corredores volumétricos anunciados", final["volumeTunnels"]);
            // Só as edições dos jogadores têm "edit": a cristalização de chunk vem em nome da Guardiã.
            var owned = Arr(final["edits"]).Select(Obj).Where(op => op["edit"] is not null).ToList();
            Check(owned.Select(op => Str(op["edit"])).SequenceEqual([Str(paint["edit"]), Str(tunnel["edit"])]),
                "edições ativas dos jogadores", owned);
            var last = owned[^1];
            Check(Str(last["kind"]) == "tunnel" && Num(Obj(Arr(last["points"])[1])["y"]) < -2.5, "corredor escavado", last);
            Check(Num(Obj(Obj(final["tiles"])["3,3"])["rev"]) == Num(tile["revision"]), "célula 3,3 na revisão do lote");

            foreach (var session in new[] { alice, bob })
            {
                var token = Str(session["token"]);
                var since = (long)Num(session["eventsFrom"]);
                var events = await h.Json(url, $"/v1/game/events?since={since}&wait=0", token: token);
                Check(Arr(events["events"]).Select(Obj).Count(e => e["op"] is not null && Str(Obj(e["op"])["kind"]) == "undo_surface") == 4,
                    "quatro undos nos eventos de " + Str(Obj(session["character"])["name"]), events["events"]);
                Check(Same(Obj((await h.Json(url, "/v1/game/state", token: token))["map"])["edits"], final["edits"]), "estado do cliente igual ao mapa");
            }

            ops = Journal(dir);
            Check(ops.Count(op => Str(op["kind"]) == "surface_batch") == 6, "seis lotes de superfície no journal",
                ops.Select(op => Str(op["kind"])).ToArray());
            Check(ops.Any(op => Str(op["kind"]) == "tile" && Str(op["cell"]) == "3,3"), "op de célula no journal");
            Check(ops.Select(op => (long)Num(op["op"])).SequenceEqual(Enumerable.Range(1, ops.Count).Select(i => (long)i)),
                "ops numeradas em sequência");
        }

        using (var s = await h.Boot(dir))
        {
            var url = s.Url;
            var replay = await h.Json(url, "/v1/game/map");
            foreach (var key in new[] { "revision", "tiles", "edits", "placements" })
                Check(Same(replay[key], final[key]), "replay de " + key, new { expected = final[key], actual = replay[key] });
            var job = Obj(Arr(replay["jobs"])[0]);
            Check(Str(job["id"]) == "jlegacy" && Num(job["progress"]) >= Num(Obj(Arr(initial["jobs"])[0])["progress"]), "job segue o relógio após replay", job);
            var token = Str((await h.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Alice" }))["token"]);
            var later = await h.Json(url, "/v1/game/command", new JsonObject { ["action"] = "sculpt", ["x"] = 8, ["z"] = 7, ["dh"] = 1 }, token);
            Check(Num(later["revision"]) > Num(replay["revision"]), "revisão cresce após o replay");
            Check(Num(Journal(dir)[^1]["op"]) > Num(ops[^1]["op"]), "journal continua a numeração");
        }
    }

    // ---------- cenário: catálogo de assets segregado, allowlist e limpeza ----------

    internal static async Task Assets(Harness h, string root)
    {
        var dir = h.TempDir();
        var approved = File.ReadAllBytes(Path.Combine(root, "assets/glb/prop.stump.glb"));
        var rejected = File.ReadAllBytes(Path.Combine(root, "assets/glb/prop.log.glb"));
        var digest = Convert.ToHexString(SHA256.HashData(approved)).ToLowerInvariant();
        var settings = new Dictionary<string, string?> { ["ULTIMA_WORLD_ID"] = "bosque", ["ULTIMA_UPLOAD_SHA256_ALLOWLIST"] = digest };
        JsonObject asset;
        using (var s = await h.Boot(dir, settings))
        {
            var token = Str((await h.Json(s.Url, "/v1/game/sessions", new JsonObject { ["name"] = "Alice" }))["token"]);
            const string endpoint = "/v1/assets/upload?name=modelo";
            Check(Str((await h.Binary(s.Url, endpoint, rejected, token, 403))["error"]) == "asset_not_approved", "GLB fora da allowlist recusado");
            asset = Obj((await h.Binary(s.Url, endpoint, approved, token))["asset"]);
            Check(Str(asset["sha256"]) == digest, "SHA-256 do GLB publicado", asset);
            Check(Same((await h.Json(s.Url, "/v1/assets"))["assets"], new JsonArray(asset.DeepClone())), "catálogo do mundo bosque", asset);
        }
        using (var s = await h.Boot(dir, new Dictionary<string, string?> { ["ULTIMA_WORLD_ID"] = "lago" }))
        {
            Check(Arr((await h.Json(s.Url, "/v1/assets"))["assets"]).Count == 0, "catálogo de outro mundo vazio");
            Check(Obj((await h.Json(s.Url, "/v1/game/map"))["tiles"]).Count == 0, "mapa de outro mundo vazio");
        }

        var assets = Path.Combine(dir, "worlds/bosque/assets");
        var live = Path.Combine(assets, Str(asset["file"]).Split('/')[^1]);
        var stale = Path.Combine(assets, "player.modelo-deadbeef.glb");
        File.WriteAllBytes(stale, rejected);
        var old = DateTime.UtcNow - TimeSpan.FromDays(32);
        foreach (var file in new[] { live, stale }) File.SetLastWriteTimeUtc(file, old);
        using (var s = await h.Boot(dir, new Dictionary<string, string?>(settings) { ["ULTIMA_ASSET_GC_DAYS"] = "30" }))
        {
            // A limpeza roda no boot e a cada 24 h; o órfão já pode ter saído antes da primeira consulta.
            for (var attempt = 0; attempt < 50 && File.Exists(stale); attempt++) await Task.Delay(100);
            var listed = Arr((await h.Json(s.Url, "/v1/assets"))["assets"]);
            Check(!File.Exists(stale) && File.Exists(live), "órfão expirado removido e arquivo vivo preservado", new { live, stale });
            Check(Same(listed, new JsonArray(asset.DeepClone())), "catálogo preservado pela limpeza", listed);
        }
    }
}
