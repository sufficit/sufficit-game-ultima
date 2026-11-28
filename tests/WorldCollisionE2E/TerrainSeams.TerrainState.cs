using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record TerrainState(MaterialState? Weather, ModelsState? Models, MapState? Map);
}
