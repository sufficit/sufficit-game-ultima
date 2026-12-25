using System.Runtime.CompilerServices;

namespace Ultima.Terrain;

/// <summary>Hands the garden to the engine when the program loads, on the page and in the terrain worker alike.</summary>
internal static class BrowserExportsContent
{
#pragma warning disable CA2255 // The worker is entered through its exports, so no Main is certain to run first.
    [ModuleInitializer]
    internal static void Supply() => WorldContent.Use(WorldGardenContent.Create());
#pragma warning restore CA2255
}
