using System.Net.Http.Headers;
using System.Text.Json;

namespace Ultima.Tools;

internal static class GameJson
{
    // The API's command and signaling endpoints require a known Content-Length.
    internal static ByteArrayContent Body<T>(T value)
    {
        var content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(value));
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return content;
    }
}
