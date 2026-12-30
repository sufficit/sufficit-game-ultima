using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Hands the server's "relocate" records to the engine, which reads them (WorldRelocation) and moves the copies
    // (WorldScatters). GraphicsGameScene.RootSoil draws their earth.
    private void RelocateScenery(string json)
    {
        foreach (var record in WorldRelocation.ReadAll(json)) RelocateCopy(record);
    }

    private void RelocateOne(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (WorldRelocation.Read(document.RootElement) is not { } record) return;
        RelocateCopy(record);
        CutScenery();
        EditRevision++;
    }

    private void RelocateCopy(WorldRelocation record)
    {
        if (_rootHollows.Record(record)) DrawHollow(record.Id);
        _garden.Scatters.Record(record, _held?.Item.Id);
    }
}
