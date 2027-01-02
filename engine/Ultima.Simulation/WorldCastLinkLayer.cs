namespace Ultima.Terrain;

/// <summary>
/// The open conversations shown between characters. It keeps what the view drew for each one and decides which lines and
/// titles to draw or drop; the view only draws, places and removes them.
/// </summary>
/// <param name="drawLine">Draws the line of a new conversation.</param>
/// <param name="drawTitle">Draws a title, already in the letters the labels have.</param>
/// <param name="drop">Removes a line or a title the view drew.</param>
internal sealed class WorldCastLinkLayer<T>(Func<T> drawLine, Func<string, T> drawTitle, Action<T> drop) where T : class
{
    /// <summary>What the view drew for each pair of characters. Change it only through the layer.</summary>
    internal Dictionary<(int From, int To), (T Line, T? Title, string Text)> Drawn { get; } = [];

    /// <summary>Follows the conversations open now, with the title of each one.</summary>
    internal void Sync(IReadOnlyDictionary<(int From, int To), string> open)
    {
        foreach (var (pair, link) in Drawn)
        {
            if (open.ContainsKey(pair)) continue;
            drop(link.Line);
            if (link.Title is not null) drop(link.Title);
            // Removing entries keeps a dictionary's enumeration valid.
            Drawn.Remove(pair);
        }
        foreach (var (pair, title) in open)
        {
            var text = WorldLabelFont.Plain(title, WorldCastExchange.TitleLetters).Trim();
            var known = Drawn.TryGetValue(pair, out var link);
            if (known && link.Text == text) continue;
            var line = known ? link.Line : drawLine();
            if (known && link.Title is not null) drop(link.Title);
            Drawn[pair] = (line, text.Length == 0 ? null : drawTitle(text), text);
        }
    }
}
