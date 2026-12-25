using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Windows;

public sealed record GameLayout(int Version, string Title, GameControl[] Controls)
{
    public static GameLayout Conversation { get; } = Load("conversation");
    public static GameLayout SceneConversation { get; } = Load("scene-conversation");
    public static GameLayout Journal { get; } = Load("journal");

    private static GameLayout Load(string name)
    {
        using var stream = typeof(GameLayout).Assembly.GetManifestResourceStream($"Ultima.Windows.Layouts.{name}.json")
            ?? throw new InvalidDataException($"Layout ausente: {name}");
        var layout = JsonSerializer.Deserialize(stream, GameLayoutJson.Default.GameLayout);
        return layout is { Version: 1 } ? layout : throw new InvalidDataException($"Layout incompatível: {name}");
    }
}
