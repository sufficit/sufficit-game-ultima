using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ultima.Tools;

internal static class LocalSite
{
    internal static async Task<WebApplication> StartAsync(string directory, int port, CancellationToken cancellation)
    {
        var root = Path.GetFullPath(directory);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException(root);
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { WebRootPath = root });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            context.Response.Headers.AccessControlAllowOrigin = "*";
            await next(context);
        });
        app.UseDefaultFiles();
        var types = new FileExtensionContentTypeProvider();
        types.Mappings[".gguf"] = "application/octet-stream";
        types.Mappings[".bin"] = "application/octet-stream";
        types.Mappings[".dat"] = "application/octet-stream";
        types.Mappings[".mjs"] = "text/javascript";
        types.Mappings[".glb"] = "model/gltf-binary";
        app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = types });
        try
        {
            await app.StartAsync(cancellation);
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    internal static string Address(WebApplication app) =>
        app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();

    internal static async Task<int> RunAsync(Options options, CancellationToken cancellation)
    {
        var port = options.Int("port", 8080);
        options.Validate(1, 1);
        await using var app = await StartAsync(options.Arguments[0], port, cancellation);
        Console.WriteLine(Address(app));
        await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
        return 0;
    }
}
