using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The name labels shown above other players and characters. It keeps what the view drew for each one and says where it
/// stands and how it turns each frame; the view only draws, places and removes them. Renderer axes.
/// </summary>
/// <param name="draw">Draws a label, already in the letters the labels have.</param>
/// <param name="feet">Where the body of a serial stands.</param>
/// <param name="lowered">How much the pose of a serial lowers its body, in metres.</param>
/// <param name="place">Puts a label at a place, turned about the up axis by an angle in radians.</param>
/// <param name="drop">Removes a label the view drew.</param>
internal sealed class WorldNameLabelLayer<T>(Func<string, T> draw, Func<int, Vector3> feet, Func<int, float> lowered,
    Action<T, Vector3, float> place, Action<T> drop) where T : class
{
    private readonly Dictionary<int, T> _drawn = [];

    /// <summary>What the view drew, by the serial of the body.</summary>
    internal IReadOnlyDictionary<int, T> Drawn => _drawn;

    /// <summary>Draws the name of a body in place of its former label. A name with nothing to show leaves no label.</summary>
    internal void Set(int serial, string? name)
    {
        Remove(serial);
        var text = WorldLabelText.Name(name);
        if (text.Length > 0) _drawn[serial] = draw(text);
    }

    /// <summary>The body left: its label goes too.</summary>
    internal void Remove(int serial)
    {
        if (_drawn.Remove(serial, out var label)) drop(label);
    }

    /// <summary>Each frame: every label stands above its body and faces the eye.</summary>
    internal void Place(Vector3 eye)
    {
        foreach (var (serial, label) in _drawn)
        {
            var position = feet(serial) + new Vector3(0, WorldLabelHeight.Name(lowered(serial)), 0);
            place(label, position, WorldLabelTurn.Yaw(eye.X, eye.Z, position.X, position.Z));
        }
    }
}
