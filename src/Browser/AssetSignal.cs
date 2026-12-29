namespace Ultima.Browser;

/// <summary>Tells the workshop that the server published or changed a model, so it reads the catalog at once.</summary>
public sealed class AssetSignal
{
    private TaskCompletionSource _next = Create();

    /// <summary>Completes at the next change. Take it before reading the catalog, so no change is missed.</summary>
    internal Task Next => _next.Task;

    internal void Raise()
    {
        var current = _next;
        _next = Create();
        current.TrySetResult();
    }

    private static TaskCompletionSource Create() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
