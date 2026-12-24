using System.Numerics;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Scattered objects the players carried elsewhere (the server's "relocate" records, one per resource id with the
    // latest place), as game-carry.js applies them. GraphicsGameScene.RootSoil draws their earth.
    private readonly Dictionary<string, (Vector3 Translation, Quaternion Rotation)> _relocations = new(StringComparer.Ordinal);

    // The records of a full edit list. A map without any costs one text search.
    private void RelocateScenery(string json)
    {
        if (!json.Contains("relocate", StringComparison.Ordinal)) return;
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array) return;
        foreach (var edit in document.RootElement.EnumerateArray()) RelocateCopy(edit);
    }

    private void RelocateOne(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!RelocateCopy(document.RootElement)) return;
        CutScenery();
        EditRevision++;
    }

    // Remembers the place too: the object's asset may still be loading.
    private bool RelocateCopy(JsonElement edit)
    {
        if (edit.ValueKind != JsonValueKind.Object || Text(edit, "kind") != "relocate" || Text(edit, "id") is not { } id) return false;
        double x = Number(edit, "x"), y = Number(edit, "y"), z = Number(edit, "z"), yaw = Number(edit, "rot");
        if (!double.IsFinite(x + y + z)) return false;
        if (!double.IsFinite(yaw)) yaw = 0;
        var place = (Translation: ToGraphics(x, y, z), Rotation: Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-yaw));
        _relocations[id] = place;
        ReadHollow(id, edit);
        // The copy in the player's hands stays there until it is put down.
        if (_held?.Item.Id == id) return true;
        foreach (var set in _scatters)
            if (set.Relocate(id, place.Translation, place.Rotation)) break;
        return true;
    }
}
