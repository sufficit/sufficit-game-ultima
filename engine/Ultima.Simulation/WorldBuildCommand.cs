using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// The world commands a building click sends to the server, as JSON. Each carries the client id the page uses to match
/// the server's answer. It uses no renderer type.
/// </summary>
internal static class WorldBuildCommand
{
    /// <summary>One more than the largest salt a client id takes.</summary>
    internal const int SaltLimit = 0x10000;

    /// <summary>The client id of a click: its number in this session and a salt that tells sessions apart.</summary>
    internal static string ClientId(int click, int salt) =>
        "c" + click.ToString(CultureInfo.InvariantCulture) + salt.ToString("x4", CultureInfo.InvariantCulture);

    /// <summary>The command that removes a placement.</summary>
    internal static string Remove(string uid, string cid) =>
        "{\"action\":\"remove\",\"uid\":\"" + JavaScriptEncoder.Default.Encode(uid) + "\",\"cid\":\"" + cid + "\"}";

    /// <summary>The operation in the tool's answer (WorldBuildTool.Click) with the client id, or "" when it has none.</summary>
    internal static string Operation(JsonElement answer, string cid)
    {
        if (!answer.TryGetProperty("op", out var op) || op.ValueKind != JsonValueKind.Object) return "";
        return op.GetRawText().TrimEnd()[..^1] + ",\"cid\":\"" + cid + "\"}";
    }
}
