internal static partial class GraphicsTiming
{
    // EncodeMs is the encode time for Graphics and the scene CPU frame time for Babylon.js; Draws counts active meshes there.
    private sealed record Measure(string Path, double ReadySeconds, double? Fps, double? CSharpMs, double? EncodeMs, double? GpuMs,
        int Draws, string? Adapter, string? Passes);
}
