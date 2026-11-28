using System.Globalization;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ultima.Server;

/// <summary>Lê app/content.json a cada uso (permite editar o conteúdo sem recompilar).</summary>
sealed class ContentStore(string path)
{
    public JsonObject? Load()
    {
        try { return JsonNode.Parse(File.ReadAllBytes(path)) as JsonObject; }
        catch (Exception) { return null; }
    }

    public JsonObject Guardia() =>
        (Load()?["npcs"] as JsonObject)?["guardia"] is JsonObject g ? (JsonObject)g.DeepClone() : new JsonObject();
}
