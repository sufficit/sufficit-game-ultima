using System.Net;

// Serves fixed files in place of the site, and counts how often each path is requested.
internal sealed class ModelSiteStub(Dictionary<string, byte[]> files) : HttpMessageHandler
{
    internal Dictionary<string, int> Requests { get; } = new(StringComparer.Ordinal);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath.TrimStart('/');
        Requests[path] = Requests.GetValueOrDefault(path) + 1;
        return Task.FromResult(files.TryGetValue(path, out var bytes)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
