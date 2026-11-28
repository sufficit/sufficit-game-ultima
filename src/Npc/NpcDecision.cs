namespace Ultima.Npc;

/// <summary>
/// Commands and dialogue state produced in response to an event.
/// Asynchronous providers submit <see cref="ReplyArrived"/> through the queue.
/// </summary>
public sealed record NpcDecision(IReadOnlyList<NpcCommand> Commands, DialogView? View)
{
    public static readonly NpcDecision Empty = new([], null);
}
