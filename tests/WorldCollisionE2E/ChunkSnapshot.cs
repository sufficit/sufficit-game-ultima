using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed record ChunkSnapshot(string MeshSource, string TerrainEngine, int TotalVertices = 0);
