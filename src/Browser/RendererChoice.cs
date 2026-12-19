namespace Ultima.Browser;

/// <summary>
/// The renderer an address starts. <c>renderer=graphics</c> or <c>renderer=babylon</c> chooses. Without it,
/// <c>render=main</c> and <c>gpu=0</c> keep Babylon.js: they ask for what only it provides (drawing on the main
/// thread, no WebGPU), and the addresses that carry them were written for it. Otherwise the deployment's default
/// applies (the <c>ultima-renderer</c> meta tag of index.html).
/// </summary>
internal static class RendererChoice
{
    internal static bool IsGraphics(Uri address, string deploymentDefault)
    {
        var query = System.Web.HttpUtility.ParseQueryString(address.Query);
        return (query.Get("renderer") ?? (KeepsBabylon(query) ? "babylon" : deploymentDefault)) == "graphics";
    }

    private static bool KeepsBabylon(System.Collections.Specialized.NameValueCollection query) =>
        query.Get("render") == "main" || query.Get("gpu") == "0";
}
