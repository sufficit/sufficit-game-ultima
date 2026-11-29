using System.Text;
using Microsoft.Playwright;

namespace Ultima.Tools;

internal static partial class VoiceAgent
{
    // Keep signaling in .NET and reuse the game's negotiation code in Chromium.
    // The browser requests only its own origin. The configured API carries the real requests.
    private static async Task ForwardSignalAsync(IRoute route, HttpClient http, TaskCompletionSource joined,
        CancellationToken cancellation)
    {
        var request = route.Request;
        var url = new Uri(request.Url);
        using var message = new HttpRequestMessage(new HttpMethod(request.Method), url.PathAndQuery.TrimStart('/'));
        if (request.PostData is { } body) message.Content = new StringContent(body, Encoding.UTF8, "application/json");
        try
        {
            using var response = await http.SendAsync(message, cancellation);
            if (!response.IsSuccessStatusCode)
                Console.Error.WriteLine($"Signal HTTP {(int)response.StatusCode} at {url.AbsolutePath}");
            await route.FulfillAsync(new()
            {
                Status = (int)response.StatusCode,
                ContentType = "application/json",
                Body = await response.Content.ReadAsStringAsync(cancellation)
            });
            if (response.IsSuccessStatusCode && url.AbsolutePath.EndsWith("/join", StringComparison.Ordinal))
                joined.TrySetResult();
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException)
        {
            if (!cancellation.IsCancellationRequested) Console.Error.WriteLine(error.Message);
            await route.AbortAsync();
        }
    }
}
