// Testes de integração do servidor Ultima (ASP.NET Core): sobem o build Release em um
// Uso: dotnet run --project tests/ServerIntegration -c Release -- [world] [assets] [garden] [diagnostics]
// O servidor precisa estar compilado: dotnet build app/UltimaServer.csproj -c Release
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

// ---------- auxiliares ----------

static class Kit
{
    public static List<JsonObject> Journal(string dir) =>
        [.. File.ReadLines(Path.Combine(dir, "world/world.journal.jsonl")).Select(line => Obj(JsonNode.Parse(line)))];

    /// <summary>
    /// O que os jogadores colocaram no mapa: células, edições com dono e colocações que não
    /// vêm da cristalização de chunks (assinada pela Guardiã, assíncrona ao tick).
    /// Revisão e progresso de jobs mudam com o tempo e ficam fora da comparação.
    /// </summary>
    public static JsonObject Owned(JsonObject map) => new()
    {
        ["tiles"] = map["tiles"]?.DeepClone(),
        ["edits"] = new JsonArray(Arr(map["edits"]).Where(op => op?["edit"] is not null).Select(op => op!.DeepClone()).ToArray()),
        ["placements"] = new JsonArray(Arr(map["placements"])
            .Where(p => !Str(p?["by"]).StartsWith("chunk ", StringComparison.Ordinal)).Select(p => p!.DeepClone()).ToArray()),
    };

    public static JsonObject Obj(JsonNode? node)
    {
        var text = node?.ToJsonString() ?? "null";
        return node as JsonObject ?? throw new Failure("esperado objeto, veio " + text[..Math.Min(text.Length, 200)]);
    }
    public static JsonArray Arr(JsonNode? node)
    {
        var text = node?.ToJsonString() ?? "null";
        return node as JsonArray ?? throw new Failure("esperado array, veio " + text[..Math.Min(text.Length, 200)]);
    }
    public static string Str(JsonNode? node) => node is null ? "" : Element(node).ValueKind == JsonValueKind.String ? Element(node).GetString() ?? "" : node.ToJsonString();
    public static double Num(JsonNode? node) => node is null ? double.NaN : Element(node).GetDouble();
    public static bool Flag(JsonNode? node) => node is not null && Element(node).ValueKind == JsonValueKind.True;
    // Números vindos do JSON podem ser inteiros ou decimais: o elemento converte, GetValue<double>() não.
    static JsonElement Element(JsonNode node) => JsonSerializer.SerializeToElement(node);

    /// <summary>Igualdade por valor: chaves ordenadas e números comparados numericamente.</summary>
    public static string Canon(JsonNode? node)
    {
        var text = new StringBuilder();
        Write(node, text);
        return text.ToString();

        static void Write(JsonNode? current, StringBuilder into)
        {
            switch (current)
            {
                case null: into.Append("null"); break;
                case JsonObject o:
                    into.Append('{');
                    var first = true;
                    foreach (var key in o.Select(pair => pair.Key).Order(StringComparer.Ordinal))
                    {
                        if (!first) into.Append(',');
                        first = false;
                        into.Append('"').Append(key).Append("\":");
                        Write(o[key], into);
                    }
                    into.Append('}');
                    break;
                case JsonArray a:
                    into.Append('[');
                    for (var i = 0; i < a.Count; i++)
                    {
                        if (i > 0) into.Append(',');
                        Write(a[i], into);
                    }
                    into.Append(']');
                    break;
                case JsonValue v when v.GetValueKind() == JsonValueKind.Number:
                    into.Append(Element(v).GetDouble().ToString("R", CultureInfo.InvariantCulture));
                    break;
                default: into.Append(current.ToJsonString()); break;
            }
        }
    }
    public static bool Same(JsonNode? a, JsonNode? b) => Canon(a) == Canon(b);
    public static void Check(bool passed, string what, object? evidence = null)
    {
        if (!passed)
        {
            var text = evidence as JsonNode ?? JsonNode.Parse(JsonSerializer.Serialize(evidence, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            var shown = text?.ToJsonString() ?? "null";
            throw new Failure($"{what}: {shown[..Math.Min(shown.Length, 600)]}");
        }
    }
    public static void Require(bool passed, string what)
    {
        if (!passed) throw new Failure(what);
    }
}
