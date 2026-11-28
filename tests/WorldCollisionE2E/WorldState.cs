using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed record WorldState(MapState? Map, AssetsState? Glb, ModelsState? Models);
