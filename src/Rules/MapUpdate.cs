namespace Ultima.Rules;

/// <summary>How a placement update fits the revision shown (see <see cref="MapRevisionGate.Reserve"/>).</summary>
public enum MapUpdate
{
    /// <summary>Out of order or before the first map: reload the full map.</summary>
    Reload,
    /// <summary>Already part of the map shown.</summary>
    Shown,
    /// <summary>The next revision, now reserved: apply it.</summary>
    Apply,
}
