using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>
/// Ativos 3D do mundo (PLAN-PLAYER-ASSETS, fases 3 e 4): catálogo compartilhado de GLBs
/// com SHA-256, geração por prompt (gerador procedural local; adapter Meshy quando
/// MESHY_API_KEY está presente) e upload dos jogadores com validação server-side
/// (magic do GLB, tamanho e limite de triângulos). Persistência em ULTIMA_DATA_DIR com
/// gravação atômica (temporário + renome), como o mapa.
/// </summary>
sealed partial class WorldAssets(string dataDir, GameWorld game, ILogger log)
{
    const int MaxAssetBytes = 2 * 1024 * 1024;   // 2 MB por GLB
    const int MaxTris = 30_000;                  // low-poly por política
    const int MaxAssets = 200;
    const int MaxPrompt = 120;

    readonly object _lock = new();
    readonly HashSet<string>? _approvedUploads = ReadUploadAllowList();

    static HashSet<string>? ReadUploadAllowList()
    {
        var raw = Environment.GetEnvironmentVariable("ULTIMA_UPLOAD_SHA256_ALLOWLIST");
        if (raw is null) return null; // instalações existentes preservam a política anterior
        var values = raw.Split([',', ';', ' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
        if (values.Any(value => value.Length != 64 || !value.All(Uri.IsHexDigit)))
            throw new InvalidOperationException("ULTIMA_UPLOAD_SHA256_ALLOWLIST contém um SHA-256 inválido.");
        return new HashSet<string>(values, StringComparer.OrdinalIgnoreCase);
    }
    JsonObject? _catalog;
    DateTime _catalogStamp;
    readonly Dictionary<string, MeshyJob> _jobs = new();
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(90) };

    string Dir => Path.Combine(dataDir, "assets");
    string CatalogPath => Path.Combine(Dir, "assets.json");

    // ---------- catálogo ----------

    JsonObject LoadCatalog()
    {
        var stamp = File.Exists(CatalogPath) ? File.GetLastWriteTimeUtc(CatalogPath) : DateTime.MinValue;
        if (_catalog is null || stamp != _catalogStamp)
        {
            try
            {
                var node = File.Exists(CatalogPath) ? JsonNode.Parse(File.ReadAllText(CatalogPath)) : null;
                _catalog = node as JsonObject ?? new JsonObject { ["version"] = 1, ["assets"] = new JsonArray() };
                if (_catalog["assets"] is not JsonArray) _catalog["assets"] = new JsonArray();
                _catalogStamp = stamp;
            }
            catch (Exception ex)
            {
                log.LogWarning("catálogo de assets ilegível: {Msg}", ex.Message);
                _catalog = new JsonObject { ["version"] = 1, ["assets"] = new JsonArray() };
                _catalogStamp = stamp;
            }
        }
        return _catalog;
    }

    void SaveCatalog(JsonObject catalog)
    {
        Directory.CreateDirectory(Dir);
        var tmp = CatalogPath + ".tmp";
        File.WriteAllText(tmp, catalog.ToJsonString(J.Opts));
        File.Move(tmp, CatalogPath, overwrite: true);
        _catalogStamp = File.GetLastWriteTimeUtc(CatalogPath);
    }

    static JsonArray AssetsOf(JsonObject catalog) => (JsonArray)catalog["assets"]!;

    static JsonObject Entry(string id, string file, string sha256, double scaleM, int tris, int bytes, string? prompt, string by)
        => new()
        {
            ["id"] = id, ["file"] = file, ["sha256"] = sha256, ["scaleM"] = Math.Round(scaleM, 3),
            ["tris"] = tris, ["bytes"] = bytes,
            ["prompt"] = prompt is null ? null : J.Cut(prompt, MaxPrompt),
            ["by"] = J.Cut(by, 40), ["at"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        };

    public JsonObject Catalog()
    {
        lock (_lock) return new JsonObject { ["version"] = 1, ["assets"] = AssetsOf(LoadCatalog()).DeepClone() };
    }

    public string[] Ids()
    {
        lock (_lock) return AssetsOf(LoadCatalog()).OfType<JsonObject>().Select(asset => J.Str(asset["id"])).ToArray();
    }

    // Armazena bytes já validados sob id único endereçado por conteúdo (id-sha8.glb).
    // A entrada recebida é completada (arquivo/hora) e devolvida já consistente.
    JsonObject Store(byte[] bytes, string sha, JsonObject entry)
    {
        var fileName = entry["id"]!.GetValue<string>() + "-" + sha[..8] + ".glb";
        entry["file"] = "file/" + fileName;
        Directory.CreateDirectory(Dir);
        var path = Path.Combine(Dir, fileName);
        File.WriteAllBytes(path + ".tmp", bytes);
        File.Move(path + ".tmp", path, overwrite: true);
        var catalog = (JsonObject)LoadCatalog().DeepClone();
        var assets = AssetsOf(catalog);
        // mesmo id já publicado: substitui a entrada (o arquivo antigo fica órfão, sem dano)
        for (var i = assets.Count - 1; i >= 0; i--)
        {
            if (assets[i]!["id"]!.GetValue<string>() == entry["id"]!.GetValue<string>()) assets.RemoveAt(i);
        }
        assets.Add(entry);
        SaveCatalog(catalog);
        _catalog = catalog;
        return entry;
    }

    public byte[]? ReadFile(string fileName)
    {
        if (!fileName.EndsWith(".glb", StringComparison.Ordinal) || fileName.Contains("..") || fileName.Contains('/'))
            return null;
        lock (_lock)
        {
            try { return File.ReadAllBytes(Path.Combine(Dir, fileName)); }
            catch (Exception) { return null; }
        }
    }

    public async Task PruneOrphansAsync(TimeSpan age, CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(24));
        try
        {
            do
            {
                lock (_lock) PruneOrphans(age);
            } while (await timer.WaitForNextTickAsync(stop));
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
    }

    private void PruneOrphans(TimeSpan age)
    {
        try
        {
            // Só um catálogo legível é autoridade suficiente para remover bytes.
            if (!File.Exists(CatalogPath) ||
                JsonNode.Parse(File.ReadAllText(CatalogPath)) is not JsonObject catalog ||
                catalog["assets"] is not JsonArray entries) return;
            var referenced = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry is not JsonObject meta) return;
                var file = J.Str(meta["file"]);
                if (!file.StartsWith("file/", StringComparison.Ordinal) || file.Length == 5) return;
                referenced.Add(file[5..]);
            }
            var olderThan = DateTime.UtcNow - age;
            foreach (var path in Directory.EnumerateFiles(Dir, "*.glb"))
            {
                var file = Path.GetFileName(path);
                if ((!file.StartsWith("player.", StringComparison.Ordinal) && !file.StartsWith("gen.", StringComparison.Ordinal)) ||
                    file.Length < 17 || file[^13] != '-' || !file[^12..^4].All(Uri.IsHexDigit) ||
                    referenced.Contains(file) || File.GetLastWriteTimeUtc(path) >= olderThan) continue;
                File.Delete(path);
                log.LogInformation("Arquivo GLB órfão expirado: {File}", file);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            log.LogWarning(ex, "Coleta de arquivos órfãos adiada");
        }
    }

    // ---------- validação GLB ----------

    /// <summary>Confere magic/estrutura e devolve o total de triângulos (0 = inválido).</summary>
    static int InspectTris(byte[] bytes)
    {
        try
        {
            if (bytes.Length < 20) return 0;
            var b = bytes;
            if (BitConverter.ToUInt32(b, 0) != 0x46546C67) return 0;           // 'glTF'
            ReadOnlySpan<byte> json = default;
            var off = 12;
            while (off + 8 <= b.Length)
            {
                var len = BitConverter.ToInt32(b, off);
                var type = BitConverter.ToUInt32(b, off + 4);
                if (len < 0 || off + 8 + len > b.Length) return 0;
                if (type == 0x4E4F534A) json = b.AsSpan(off + 8, len);         // 'JSON'
                off += 8 + len;
            }
            if (json.IsEmpty) return 0;
            var doc = JsonNode.Parse(json.ToArray());
            var meshes = doc?["meshes"] as JsonArray;
            if (meshes is null || meshes.Count == 0) return 0;
            static int? CountOf(JsonNode? doc, JsonNode? index)
            {
                if (index is null || doc?["accessors"] is not JsonArray acc) return null;
                var i = (int)index;
                return i >= 0 && i < acc.Count && acc[i] is { } a ? (int?)a["count"] : null;
            }
            var tris = 0;
            foreach (var mesh in meshes)
            {
                foreach (var prim in (JsonArray?)mesh!["primitives"] ?? [])
                {
                    if (prim is null) return 0;
                    var t = CountOf(doc, prim["indices"]) / 3
                            ?? CountOf(doc, prim["attributes"]?["POSITION"]) / 3;
                    if (t is null) return 0;
                    tris += t.Value;
                }
            }
            return tris;
        }
        catch (Exception) { return 0; }
    }

    // ---------- upload (fase 4) ----------

    public (int, JsonObject) Upload(string? token, byte[] bytes, string? rawName, double scaleM)
    {
        if (!game.HasSession(token)) return (401, J.Err("invalid_token"));
        if (bytes.Length is < 200 or > MaxAssetBytes) return (413, J.Err("size_limit_2mb"));
        var tris = InspectTris(bytes);
        if (tris <= 0) return (415, J.Err("not_a_glb"));
        if (tris > MaxTris) return (422, J.Err("too_many_triangles"));
        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (_approvedUploads is not null && !_approvedUploads.Contains(sha)) return (403, J.Err("asset_not_approved"));
        lock (_lock)
        {
            if (AssetsOf(LoadCatalog()).Count >= MaxAssets) return (507, J.Err("catalog_full"));
            var id = "player." + Slug(rawName, "modelo");
            var by = game.SessionName(token) ?? "jogador";
            var scale = Math.Clamp(scaleM <= 0 ? 1 : scaleM, 0.05, 12);
            JsonObject entry;
            try { entry = Store(bytes, sha, Entry(id, "", sha, scale, tris, bytes.Length, null, by)); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                log.LogError("armazenamento de assets indisponível (upload): {Msg}", ex.Message);
                return (507, J.Err("storage_unavailable"));
            }
            log.LogInformation("asset {Id} enviado por {By} ({Tris} tris)", id, by, tris);
            return (200, new JsonObject { ["asset"] = entry.DeepClone() });
        }
    }

    static string Slug(string? raw, string fallback)
    {
        var sb = new StringBuilder();
        foreach (var ch in (raw ?? "").ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(ch)) sb.Append(ch);
            else if (ch is '-' or '_' or ' ') { if (sb.Length > 0 && sb[^1] != '-') sb.Append('-'); }
            if (sb.Length >= 40) break;
        }
        var s = sb.ToString().Trim('-');
        return s.Length >= 2 ? s : fallback;
    }

    // ---------- geração (fase 3) ----------

    public (int, JsonObject) Generate(string? token, string? prompt, string? seedText)
    {
        if (!game.HasSession(token)) return (401, J.Err("invalid_token"));
        var clean = J.Clean(prompt ?? "", MaxPrompt);
        if (clean.Length == 0) return (400, J.Err("prompt_required"));
        var by = game.SessionName(token) ?? "jogador";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(clean + "\u0001" + (seedText ?? "")));
        var seed = BitConverter.ToInt32(hash, 0);

        var meshyKey = Environment.GetEnvironmentVariable("MESHY_API_KEY");
        if (!string.IsNullOrWhiteSpace(meshyKey))
        {
            var job = new MeshyJob(Guid.NewGuid().ToString("N")[..12], clean, by);
            lock (_jobs) { _jobs[job.Id] = job; }
            _ = RunMeshyAsync(job, meshyKey, seed);
            return (202, new JsonObject { ["job"] = job.Id, ["engine"] = "meshy" });
        }

        // Gerador local (procedural, determinístico por prompt+seed): pipeline completo
        // sem depender de serviço externo — mesmo catálogo, mesmo hash, mesma verificação.
        var bytes = GlbProcedural.Build(clean, seed);
        var tris = InspectTris(bytes);
        lock (_lock)
        {
            if (AssetsOf(LoadCatalog()).Count >= MaxAssets) return (507, J.Err("catalog_full"));
            var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
            var id = "gen." + Slug(clean, "cristal") + "-" + sha[..6];
            JsonObject entry;
            try { entry = Store(bytes, sha, Entry(id, "", sha, GlbProcedural.ScaleM, tris, bytes.Length, clean, by)); }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                log.LogError("armazenamento de assets indisponível (generate): {Msg}", ex.Message);
                return (507, J.Err("storage_unavailable"));
            }
            return (200, new JsonObject { ["engine"] = "local", ["asset"] = entry.DeepClone() });
        }
    }

    public (int, JsonObject) Job(string? token, string jobId)
    {
        if (!game.HasSession(token)) return (401, J.Err("invalid_token"));
        MeshyJob? job;
        lock (_jobs) { _jobs.TryGetValue(jobId, out job); }
        if (job is null) return (404, J.Err("job_not_found"));
        var o = new JsonObject { ["id"] = job.Id, ["status"] = job.Status, ["error"] = job.Error };
        if (job.Asset is { } a) o["asset"] = a.DeepClone();
        return (200, o);
    }

    /// <summary>Adapter Meshy (text-to-3D): cria a tarefa, aguarda conclusão e baixa o GLB.
    /// Ativado por MESHY_API_KEY; sem a chave a geração usa o motor local.</summary>
    async Task RunMeshyAsync(MeshyJob job, string key, int seed)
    {
        try
        {
            using var create = new HttpRequestMessage(HttpMethod.Post, "https://api.meshy.ai/openapi/v2/text-to-3d");
            create.Headers.Authorization = new("Bearer", key);
            create.Content = JsonContent.Create(new { mode = "preview", prompt = job.Prompt, art_style = "lowpoly" });
            using var created = await Http.SendAsync(create);
            var createdJson = JsonNode.Parse(await created.Content.ReadAsStringAsync());
            var taskId = createdJson?["result"]?.ToString();
            if (!created.IsSuccessStatusCode || string.IsNullOrEmpty(taskId))
            {
                job.Status = "error";
                job.Error = "meshy_create_failed";
                return;
            }
            for (var attempt = 0; attempt < 60 && job.Status == "running"; attempt++)
            {
                await Task.Delay(TimeSpan.FromSeconds(5));
                using var poll = new HttpRequestMessage(HttpMethod.Get, "https://api.meshy.ai/openapi/v2/text-to-3d/" + taskId);
                poll.Headers.Authorization = new("Bearer", key);
                using var polled = await Http.SendAsync(poll);
                var status = JsonNode.Parse(await polled.Content.ReadAsStringAsync())?["status"]?.ToString();
                if (status == "SUCCEEDED")
                {
                    var urls = JsonNode.Parse(await polled.Content.ReadAsStringAsync());
                    var url = urls?["pbr_model_url"]?.ToString() ?? urls?["model_url"]?.ToString();
                    if (string.IsNullOrEmpty(url)) { job.Status = "error"; job.Error = "meshy_no_model_url"; return; }
                    var bytes = await Http.GetByteArrayAsync(url);
                    var tris = InspectTris(bytes);
                    if (tris <= 0 || tris > MaxTris || bytes.Length > MaxAssetBytes) { job.Status = "error"; job.Error = "meshy_model_rejected"; return; }
                    lock (_lock)
                    {
                        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
                        var id = "gen." + Slug(job.Prompt, "modelo") + "-" + sha[..6];
                        job.Asset = Store(bytes, sha, Entry(id, "", sha, 1.0, tris, bytes.Length, job.Prompt, job.By));
                        job.Status = "done";
                    }
                    return;
                }
                if (status is "FAILED" or "EXPIRED") { job.Status = "error"; job.Error = "meshy_" + status?.ToLowerInvariant(); return; }
            }
            if (job.Status == "running") { job.Status = "error"; job.Error = "meshy_timeout"; }
        }
        catch (Exception ex)
        {
            job.Status = "error";
            job.Error = J.Cut(ex.Message, 80);
            log.LogWarning("job Meshy {Id} falhou: {Msg}", job.Id, ex.Message);
        }
    }
}
