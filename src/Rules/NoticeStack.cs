namespace Ultima.Rules;

/// <summary>
/// Messages on screen, oldest first. A message that is already there is counted instead of stacked again,
/// so insisting on an action never covers the game. The clock comes from the caller.
/// </summary>
public sealed class NoticeStack
{
    public const int Capacity = 5;

    private readonly List<Notice> _items = [];

    public IReadOnlyList<Notice> Items => _items;

    /// <summary>When the next message leaves; none while the stack is empty or every message is held.</summary>
    public DateTime? NextExpiry => _items.Where(item => !item.Held).Min(item => (DateTime?)item.ExpiresAt);

    public void Add(string message, string severity, DateTime expiresAt, DateTime now)
    {
        Expire(now);
        var duration = expiresAt - now;
        var index = _items.FindIndex(item => item.Message == message && item.Severity == severity);
        if (index >= 0)
        {
            var shown = _items[index];
            _items[index] = shown with { Count = shown.Count + 1, Duration = duration, ExpiresAt = expiresAt };
            return;
        }
        if (_items.Count == Capacity) _items.RemoveAt(0);
        _items.Add(new(Guid.NewGuid(), message, severity, 1, duration, expiresAt));
    }

    /// <summary>A message under the pointer or with the focus stays; its full time restarts when it is left.</summary>
    public void Hold(Guid id, bool held, DateTime now)
    {
        var index = _items.FindIndex(item => item.Id == id);
        if (index < 0) return;
        var item = _items[index];
        _items[index] = item with { Held = held, ExpiresAt = now + item.Duration };
    }

    public void Dismiss(Guid id) => _items.RemoveAll(item => item.Id == id);

    public void Expire(DateTime now) => _items.RemoveAll(item => !item.Held && item.ExpiresAt <= now);
}
