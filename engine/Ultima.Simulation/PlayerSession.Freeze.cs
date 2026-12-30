using System.Text.Json;

namespace Ultima.Terrain;

// Holding the player still while a conversation or a window is open, the same way for every view.
internal sealed partial class PlayerSession
{
    /// <summary>
    /// Freezes or frees the player from the page's JSON [frozen, speaker] and takes the speaker as the partner of the
    /// conversation. The walk stops either way; freezing also releases the keys and touch sticks, and keeps the gamepad,
    /// which is read again on every frame.
    /// </summary>
    internal void Freeze(PlayerSimulation body, WorldTalk talk, string json)
    {
        using var document = JsonDocument.Parse(json);
        var values = document.RootElement;
        var count = values.ValueKind == JsonValueKind.Array ? values.GetArrayLength() : 0;
        body.Frozen = count > 0 && values[0].ValueKind == JsonValueKind.True;
        talk.Open(body.Frozen, body.Frozen && count > 1 && values[1].ValueKind == JsonValueKind.String ? values[1].GetString() : null);
        Movement.Stop();
        if (body.Frozen) ClearInput(true);
    }
}
