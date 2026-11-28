using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed record CollectedResource(string? Id, string Item, string Kind, double? X, double? Z, TerrainBrush? Brush);
